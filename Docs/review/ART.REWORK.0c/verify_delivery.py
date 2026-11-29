#!/usr/bin/env python3
"""Проверяет исходники, сериализацию и сохранённые результаты #105, без запуска Unity."""

import argparse
import hashlib
import json
import re
import struct
import subprocess
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
SCENE = "Assets/_Game/Scenes/Battle.unity"
PROTECTED = (
    "Assets/Settings", "Assets/_Game/Configs", "Assets/_Game/Scripts/Domain",
    "Assets/_Game/Scripts/Application", "Assets/_Game/Scripts/Infrastructure",
    "Assets/_Game/Art/UI", "Assets/_Game/Art/Shaders", "Assets/_Game/Art/Sprites", "Assets/_Game/Art/Materials",
    "Assets/_Game/Prefabs/ART3", "Assets/_Game/Prefabs/ART4", "Assets/_Game/Scenes/MainMenu.unity",
    "ArtSource", "Packages", "ProjectSettings",
)


def require(condition, description):
    if not condition:
        raise ValueError(description)


def git(*args):
    return subprocess.check_output(["git", *args], cwd=ROOT)


def digest(content):
    return hashlib.sha256(content).hexdigest()


def read_json(relative):
    return json.loads((HERE / relative).read_text())


def scene_documents(content):
    pattern = rb"^--- !u!(\d+) &(-?\d+)[^\n]*\n.*?(?=^--- |\Z)"
    documents = {int(match[2]): (int(match[1]), match[0])
                 for match in re.finditer(pattern, content, re.M | re.S)}
    require(len(documents) == len(re.findall(rb"^--- !u!", content, re.M)),
            "duplicate or unreadable Unity scene local ID")
    return documents


def verify_scene(before, source):
    old = scene_documents(git("show", f"{before}:{SCENE}"))
    current = scene_documents(git("show", f"{source}:{SCENE}"))
    removed = old.keys() - current.keys()
    added = current.keys() - old.keys()
    changed = {ref for ref in old.keys() & current.keys() if old[ref] != current[ref]}
    socket_path = f"Assets/_Game/Prefabs/ART4/P_Environment_BuildSocket.prefab.meta"
    socket_meta = git("show", f"{before}:{socket_path}")
    guid = re.search(rb"^guid: ([0-9a-f]+)", socket_meta, re.M)[1]
    sockets = [ref for ref in removed if old[ref][0] == 1001 and b"guid: " + guid in old[ref][1]]
    require(len(sockets) == 81 and len(removed) == 164, "unexpected removed scene documents")
    require(len(added) == 6 and changed == {1773736869, 235507576, 665783638, 665783639,
                                          665783640, 665783641, 747274976}, "unexpected scene reference changes")
    require(removed - set(sockets) == {
        ref for ref in removed if old[ref][0] == 4
    } | {723859972}, "unexpected removed scene objects")
    require(b"m_Name: Build Sockets" in old[723859972][1] and
            all(b"guid: " + guid not in doc for _, doc in current.values()), "deployed socket remains")
    require(sum(b"m_Name: Available Build Marks" in current[ref][1] for ref in added) == 1,
            "contextual mark renderer binding missing")
    return len(old.keys() & current.keys()) - len(changed)


def verify_suite(name):
    payload = read_json(f"reports/{name}.json")
    if name == "PlayMode":
        require(payload["status"] == "completed", "PlayMode is incomplete")
    totals = {key.lower(): value for key, value in (payload.get("Summary") or payload["summary"]).items()}
    results = payload.get("Results") or payload["results"]
    unique = {result["FullName"] for result in results}
    require(totals["total"] == totals["passed"] == len(unique) == len(results) > 0 and
            all(totals[key] == 0 for key in ("failed", "skipped", "inconclusive")) and
            all(result["Status"] == "Passed" for result in results), f"{name} has nonpassing, duplicate or missing results")
    return totals["passed"]


def verify_media(manifest, decode):
    for name, expected in manifest["png"].items():
        data = (HERE / name).read_bytes()
        require(data[:8] == b"\x89PNG\r\n\x1a\n" and
                list(struct.unpack(">II", data[16:24])) == expected, f"unexpected PNG header: {name}")
    video = manifest["video"]
    file = HERE / video["path"]
    if decode:
        probe = json.loads(subprocess.check_output([
            "ffprobe", "-v", "error", "-count_frames", "-select_streams", "v:0",
            "-show_entries", "stream=codec_name,width,height,nb_read_frames", "-of", "json", str(file)
        ]))["streams"][0]
        require(probe == {
            "codec_name": "h264", "width": video["width"], "height": video["height"],
            "nb_read_frames": str(video["frames"])
        }, "video stream metadata mismatch")
        subprocess.run(["ffmpeg", "-v", "error", "-xerror", "-i", str(file), "-f", "null", "-"], check=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--require-capture-inputs", action="store_true",
                        help="требовать четыре локальных render inputs, использованных при записи")
    parser.add_argument("--decode-video", action="store_true", help="проверить декодирование через ffprobe и ffmpeg")
    args = parser.parse_args()
    manifest = read_json("manifest.json")
    source, before = manifest["source"], manifest["baseline"]
    for directory, tree in manifest["trees"].items():
        require(git("rev-parse", f"{source}:{directory}").decode().strip() == tree, f"tested tree: {directory}")
        require(git("rev-parse", f"HEAD:{directory}").decode().strip() == tree, f"current tree: {directory}")
    protected_diff = git("diff", "--name-only", before, source, "--", *PROTECTED)
    require(not protected_diff, f"protected source changed: {protected_diff!r}")
    preserved = verify_scene(before, source)

    carry = manifest["carry"]
    local_count = 0
    for path, expected in carry.items():
        canonical = digest(git("show", f"{source}:{path}"))
        actual = digest((ROOT / path).read_bytes())
        require(actual == expected or (not args.require_capture_inputs and actual == canonical), f"render carry: {path}")
        local_count += actual == expected
    inputs = read_json("reports/render-inputs.json")
    for path, expected in inputs["files"].items():
        if path in carry:
            require(expected == carry[path], f"capture hash: {path}")
        else:
            require(digest((ROOT / path).read_bytes()) == expected, f"render dependency: {path}")
    cached_count = 0
    for dependency in inputs["packageFiles"].values():
        package_file = ROOT / dependency["resolved"]
        if package_file.is_file():
            require(digest(package_file.read_bytes()) == dependency["sha256"], f"package render input: {package_file}")
            cached_count += 1
        else:
            require(not args.require_capture_inputs, f"missing package render input: {package_file}")
    runtime_changes = git("diff", "--name-only", source, "--", "Assets", "Packages", "ProjectSettings")
    require(set(runtime_changes.decode().splitlines()).issubset(carry), "unrecorded runtime changes")
    for path, expected in manifest["artifacts"].items():
        require(digest((HERE / path).read_bytes()) == expected, f"artifact: {path}")
    verify_media(manifest, args.decode_video)
    compile_result = read_json("reports/compile.json")
    require(compile_result["status"] == "completed" and not compile_result["failed"] and
            not compile_result["compilationFailed"] and not compile_result["errors"], "compile receipt")
    static = (HERE / "reports/static.txt").read_text()
    require("Ran 38 tests" in static and "\nOK\nStatic Unity checks: PASS" in static, "static receipt")
    rebuild = read_json("reports/roundtrip.json")
    result = rebuild["result"]
    require(rebuild["success"] and result["stable"] and result["first"] == result["second"] and
            not result["battleReferences"] and not result["menuReferences"], "builder/reference receipt")
    edit, play = verify_suite("EditMode"), verify_suite("PlayMode")
    print(f"PASS | source {source} | preserved scene objects {preserved} | EditMode {edit} | PlayMode {play} | "
          f"render inputs {len(inputs['files'])} | package cache {cached_count}/{len(inputs['packageFiles'])} | "
          f"exact local carry {local_count}/{len(carry)} | "
          f"PNG {len(manifest['png'])} | MP4 frames {manifest['video']['frames']}")


if __name__ == "__main__":
    try:
        main()
    except (OSError, ValueError, subprocess.SubprocessError) as exc:
        raise SystemExit(f"FAIL | {exc}") from exc
