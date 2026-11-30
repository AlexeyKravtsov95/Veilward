#!/usr/bin/env python3
"""Проверяет исходники, сериализацию, ассеты, delivery SHA-256 (P3 #109) и сохранённые результаты ART.REWORK.1e (#117), без запуска Unity."""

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
    "Assets/Settings",
    "Assets/_Game/Configs",
    "Assets/_Game/Scripts/Domain",
    "Assets/_Game/Scripts/Application",
    "Assets/_Game/Scripts/Infrastructure",
    "Assets/_Game/Art/UI",
    "Assets/_Game/Art/Shaders",
    "Assets/_Game/Art/Materials",
    "Assets/_Game/Art/Models",
    "Assets/_Game/Prefabs/ART3",
    "Assets/_Game/Prefabs/ART4",
    "Assets/_Game/Prefabs/ART5",
    "Assets/_Game/Scenes/MainMenu.unity",
    "Assets/_Game/Scenes/Bootstrap.unity",
    "Packages",
    "ProjectSettings",
)
PROTECTED_INK_FILES = (
    "Assets/_Game/Prefabs/InkAndLanterns/Flame1.prefab",
    "Assets/_Game/Prefabs/InkAndLanterns/Flame2.prefab",
    "Assets/_Game/Prefabs/InkAndLanterns/Flame3.prefab",
    "Assets/_Game/Prefabs/InkAndLanterns/Tide1.prefab",
    "Assets/_Game/Prefabs/InkAndLanterns/Tide2.prefab",
    "Assets/_Game/Prefabs/InkAndLanterns/Tide3.prefab",
    "Assets/_Game/Prefabs/InkAndLanterns/Gale1.prefab",
    "Assets/_Game/Prefabs/InkAndLanterns/Gale2.prefab",
    "Assets/_Game/Prefabs/InkAndLanterns/Gale3.prefab",
    "Assets/_Game/Prefabs/InkAndLanterns/Stone1.prefab",
    "Assets/_Game/Prefabs/InkAndLanterns/Stone2.prefab",
    "Assets/_Game/Prefabs/InkAndLanterns/Stone3.prefab",
    "Assets/_Game/Prefabs/InkAndLanterns/Steam1.prefab",
    "Assets/_Game/Prefabs/InkAndLanterns/Steam2.prefab",
    "Assets/_Game/Prefabs/InkAndLanterns/Steam3.prefab",
    "Assets/_Game/Prefabs/InkAndLanterns/Shade.prefab",
    "Assets/_Game/Prefabs/InkAndLanterns/Warden.prefab",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Flame1Shrine.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Flame1Fox.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Flame2Shrine.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Flame2Fox.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Flame3Shrine.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Flame3Fox.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Tide1Shrine.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Tide1Bell.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Tide1Spirit.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Tide2Shrine.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Tide2Bell.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Tide2Spirit.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Tide3Shrine.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Tide3Bell.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Tide3Spirit.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Gale1Shrine.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Gale1Talisman.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Gale1Spirit.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Gale2Shrine.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Gale2Talisman.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Gale2Spirit.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Gale3Shrine.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Gale3Talisman.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Gale3Spirit.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Stone1Shrine.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Stone1Seal.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Stone1Spirit.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Stone2Shrine.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Stone2Seal.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Stone2Spirit.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Stone3Shrine.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Stone3Seal.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Stone3Spirit.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Steam1Shrine.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Steam1Plume.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Steam1Spirit.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Steam2Shrine.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Steam2Plume.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Steam2Spirit.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Steam3Shrine.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Steam3Plume.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/Steam3Spirit.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/ShadeStride0.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/ShadeStride1.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/ShadeStride2.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/WardenStride0.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/WardenStride1.png",
    "Assets/_Game/Art/Sprites/InkAndLanterns/WardenStride2.png",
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
    documents = {
        int(match[2]): (int(match[1]), match[0])
        for match in re.finditer(pattern, content, re.M | re.S)
    }
    require(
        len(documents) == len(re.findall(rb"^--- !u!", content, re.M)),
        "duplicate or unreadable Unity scene local ID",
    )
    return documents


def verify_scene(before, source):
    old = scene_documents(git("show", f"{before}:{SCENE}"))
    current = scene_documents(git("show", f"{source}:{SCENE}"))
    removed = old.keys() - current.keys()
    added = current.keys() - old.keys()
    changed = {ref for ref in old.keys() & current.keys() if old[ref] != current[ref]}
    require(not removed and not added, f"unexpected scene topology change: removed={removed}, added={added}")

    storm_guids = []
    for level in (1, 2, 3):
        meta = git("show", f"{source}:Assets/_Game/Prefabs/InkAndLanterns/Storm{level}.prefab.meta")
        storm_guids.append(re.search(rb"^guid: ([0-9a-f]+)", meta, re.M)[1])

    controller_docs = [ref for ref in changed if b"inkStormLevels:" in current[ref][1]]
    require(len(controller_docs) == 1, "BattleSceneController inkStormLevels binding missing")
    controller_body = current[controller_docs[0]][1]
    for guid in storm_guids:
        require(b"guid: " + guid in controller_body, f"missing Storm prefab GUID in Battle.unity: {guid.decode()}")

    for ref in changed - set(controller_docs):
        require(b"m_BestFit: 0" in current[ref][1], f"unexpected scene object diff: {ref}")
    return len(old.keys() & current.keys()) - len(changed)


def verify_delivery_hashes(source):
    manifest_bytes = git("show", f"{source}:ArtSource/InkAndLanterns/delivery_hashes.json")
    manifest = json.loads(manifest_bytes)
    sprites = manifest["sprites"]
    require(len(sprites) == 57, f"expected 57 sprite delivery hashes, got {len(sprites)}")
    for filename, expected in sprites.items():
        disk_path = ROOT / "Assets/_Game/Art/Sprites/InkAndLanterns" / filename
        require(disk_path.is_file(), f"missing sprite: {filename}")
        require(digest(disk_path.read_bytes()) == expected, f"sprite delivery SHA-256 mismatch: {filename}")
    return len(sprites)


def verify_suite(name):
    payload = read_json(f"reports/{name}.json")
    if name == "PlayMode":
        require(payload["status"] == "completed", "PlayMode is incomplete")
    totals = {key.lower(): value for key, value in (payload.get("Summary") or payload["summary"]).items()}
    results = payload.get("Results") or payload["results"]
    unique = {result["FullName"] for result in results}
    require(
        totals["total"] == totals["passed"] == len(unique) == len(results) > 0
        and all(totals[key] == 0 for key in ("failed", "skipped", "inconclusive"))
        and all(result["Status"] == "Passed" for result in results),
        f"{name} has nonpassing, duplicate or missing results",
    )
    return totals["passed"]


def verify_media(manifest, decode):
    for name, expected in manifest["png"].items():
        data = (HERE / name).read_bytes()
        require(
            data[:8] == b"\x89PNG\r\n\x1a\n" and list(struct.unpack(">II", data[16:24])) == expected,
            f"unexpected PNG header/dimensions: {name}",
        )
    video = manifest["video"]
    file = HERE / video["path"]
    require(file.is_file() and file.stat().st_size > 0, f"missing video: {file}")
    if decode:
        probe = json.loads(
            subprocess.check_output(
                [
                    "ffprobe",
                    "-v",
                    "error",
                    "-count_frames",
                    "-select_streams",
                    "v:0",
                    "-show_entries",
                    "stream=codec_name,width,height,nb_read_frames",
                    "-of",
                    "json",
                    str(file),
                ]
            )
        )["streams"][0]
        require(
            probe
            == {
                "codec_name": "h264",
                "width": video["width"],
                "height": video["height"],
                "nb_read_frames": str(video["frames"]),
            },
            f"video stream metadata mismatch: {probe}",
        )
        subprocess.run(["ffmpeg", "-v", "error", "-xerror", "-i", str(file), "-f", "null", "-"], check=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--require-capture-inputs",
        action="store_true",
        help="требовать четыре локальных render inputs, использованных при записи",
    )
    parser.add_argument(
        "--decode-video",
        action="store_true",
        help="проверить декодирование видео через ffprobe и ffmpeg",
    )
    args = parser.parse_args()

    manifest = read_json("manifest.json")
    source, before = manifest["source"], manifest["baseline"]
    for directory, tree in manifest["trees"].items():
        require(git("rev-parse", f"{source}:{directory}").decode().strip() == tree, f"tested tree: {directory}")
        require(git("rev-parse", f"HEAD:{directory}").decode().strip() == tree, f"current tree: {directory}")

    protected_diff = git("diff", "--name-only", before, source, "--", *PROTECTED, *PROTECTED_INK_FILES)
    require(not protected_diff, f"protected source changed: {protected_diff!r}")
    preserved = verify_scene(before, source)
    sprite_count = verify_delivery_hashes(source)

    carry = manifest["carry"]
    local_count = 0
    for path, expected in carry.items():
        canonical = digest(git("show", f"{source}:{path}"))
        actual = digest((ROOT / path).read_bytes())
        require(actual == expected or (not args.require_capture_inputs and actual == canonical), f"render carry: {path}")
        local_count += actual == expected

    inputs = read_json("reports/render-inputs.json")
    require(inputs["quality"] == "Mobile" and inputs["effectivePipeline"] == "Assets/Settings/Mobile_RPAsset.asset", "Mobile URP profile receipt")
    for path in inputs["virtualInputs"]:
        require(path not in inputs["files"], f"virtual dependency claimed as hashed bytes: {path}")
    for path, expected in inputs["files"].items():
        if path in carry:
            require(expected == carry[path], f"capture hash: {path}")
        else:
            require(digest((ROOT / path).read_bytes()) == expected, f"render dependency: {path}")

    runtime_changes = git("diff", "--name-only", source, "--", "Assets", "Packages", "ProjectSettings", "ArtSource", "Scripts")
    require(set(runtime_changes.decode().splitlines()).issubset(carry), f"unrecorded runtime changes: {runtime_changes!r}")

    for path, expected in manifest["artifacts"].items():
        require(digest((HERE / path).read_bytes()) == expected, f"artifact: {path}")

    verify_media(manifest, args.decode_video)

    compile_result = read_json("reports/compile.json")
    require(
        compile_result["status"] in ("completed", "up_to_date")
        and not compile_result["failed"]
        and not compile_result["compilationFailed"]
        and not compile_result["errors"],
        "compile receipt",
    )
    static = (HERE / "reports/static.txt").read_text()
    require("Ran 38 tests" in static and "\nOK\nStatic Unity checks: PASS" in static, "static receipt")
    sprite_regen = read_json("reports/sprite-regeneration.json")
    require(
        all(
            sprite_regen[k]["returncode"] == 0
            for k in ("strictDeliveryHashes", "strictByteRegenerationAll", "strictByteRegenerationStorm", "semanticRgbaCheckAll")
        ),
        "sprite regeneration receipt",
    )
    rebuild = read_json("reports/roundtrip.json")
    result = rebuild["result"]
    require(
        rebuild["success"]
        and result["stable"]
        and result["first"] == result["second"]
        and not result["unityReserialized"]
        and not result["battleReferences"]
        and not result["menuReferences"],
        "builder/reference receipt",
    )
    edit, play = verify_suite("EditMode"), verify_suite("PlayMode")
    print(
        f"PASS | source {source} | quality {inputs['quality']} ({inputs['effectivePipeline']}) | "
        f"preserved scene objects {preserved} | sprites {sprite_count} | "
        f"EditMode {edit} | PlayMode {play} | render inputs {len(inputs['files'])} (+{len(inputs['virtualInputs'])} virtual) | "
        f"exact local carry {local_count}/{len(carry)} | PNG {len(manifest['png'])} | "
        f"MP4 frames {manifest['video']['frames']}"
    )


if __name__ == "__main__":
    try:
        main()
    except (OSError, ValueError, subprocess.SubprocessError) as exc:
        raise SystemExit(f"FAIL | {exc}") from exc
