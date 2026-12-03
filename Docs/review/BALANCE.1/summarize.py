#!/usr/bin/env python3
"""Build a wave table from AbilityBossTrace reports and their gzip traces."""

import argparse
import gzip
import hashlib
import json
import re
from collections import defaultdict
from pathlib import Path


CAST = re.compile(r"center=(\S+) accepted=\d+ hits=(\d+) applied=(\d+)")
REACTION_COUNT = 4


def read_run(report_path):
    report = json.loads(report_path.read_text())
    raw = gzip.decompress(report_path.with_suffix(".trace.gz").read_bytes())
    if hashlib.sha256(raw).hexdigest() != report["traceSha256"]:
        raise ValueError(f"Trace hash mismatch: {report_path}")

    spawns, deaths, hits, leaks = {}, {}, defaultdict(list), {}
    previous = {}
    for line in raw.decode().splitlines():
        if not line.startswith("S|"):
            continue
        _, _, wave, tick, *fields = line.split("|")
        wave, tick = int(wave) + 1, int(tick)
        live = {}
        for field in fields:
            if field.startswith("E:"):
                enemy, _, hp, distance, *_ = field[2:].split(",")
                enemy = int(enemy)
                live[enemy] = int(hp), float(distance)
                spawns.setdefault(enemy, (wave, tick))
            elif field.startswith("D:"):
                _, seq, origin, tower, _, _, enemy, *data = field[2:].split(",")
                enemy = int(enemy)
                hits[enemy].append((tick, int(seq), origin, tower, int(data[7])))
                if data[10] == "True":
                    deaths[enemy] = tick
        for enemy in previous.keys() - live.keys():
            if enemy not in deaths:
                hp, distance = previous[enemy]
                leaks[enemy] = tick, hp, distance
        previous = live

    actions = defaultdict(list)
    starts = {}
    for receipt in report["receipts"]:
        wave, tick, command, gold, _, _ = receipt.split("|")
        wave, tick = int(wave), int(tick)
        if command == "Start":
            starts[wave] = tick, int(gold.removeprefix("Gold="))
        elif command.startswith(("Choose ", "Cast ", "place ", "upgrade ", "sell ", "Skipped ")):
            actions[wave].append((tick, command))

    by_wave = defaultdict(list)
    for enemy in report["enemies"]:
        enemy_id = enemy["id"]
        wave, spawn_tick = spawns[enemy_id]
        by_wave[wave].append((enemy, spawn_tick))

    return report, starts, actions, by_wave, deaths, hits, leaks


def render(title, report_path):
    report, starts, actions, by_wave, deaths, hits, leaks = read_run(report_path)
    yield f"### {title}"
    yield ""
    yield f'**{report["outcome"]}** · trace SHA-256 `{report["traceSha256"]}`.'
    yield ""
    yield "| Волна | Утечки | HP до → после | Золото до / старт / после | Убийства | TTK, тики | +HP реакций¹ | Армия | Действия | Печать² |"
    yield "|---:|---:|---:|---:|---:|---:|---:|---|---|---|"
    before_hp, before_gold, before_cells = 20, 150, [0] * REACTION_COUNT
    first = None
    boss_line = None
    for wave in report["waves"]:
        number = wave["wave"]
        start_tick, combat_gold = starts[number]
        rows = by_wave[number]
        times = [deaths[e["id"]] - spawn for e, spawn in rows if e["lethal"]]
        escaped = [e for e, _ in rows if e["leaked"]]
        effects = "/".join(str(total - before) for total, before in zip(wave["cells"], before_cells))
        # Wire содержит дополнительный хвост ability после первого полного JSON.
        checkpoint, _ = json.JSONDecoder().raw_decode(wave["checkpoint"])
        army = ", ".join(
            f'{t["towerId"]}:{t["towerTypeId"]} L{t["level"]}({t["x"]},{t["y"]})'
            for t in checkpoint["towers"]
        )
        commands, casts = [], []
        for tick, command in actions[number]:
            if command.startswith("Cast "):
                center, count, applied = CAST.search(command).groups()
                casts.append(f'{tick - start_tick} @ ({center}) · {count}/{applied}')
            elif command.startswith("Choose "):
                choice = command.split("=")[-1].split()[0]
                commands.append(f'открыть {choice}')
            else:
                commands.append(command.split(" refund=0")[0])
        commands_text, casts_text = "<br>".join(commands), "<br>".join(casts)
        times_text = f'{min(times)}–{max(times)}' if times else "—"
        yield (
            f'| {number} | {len(escaped)} | {before_hp} → {wave["hp"]} | '
            f'{before_gold} / {combat_gold} / {wave["gold"]} | {len(times)} | {times_text} | '
            f'{effects} | {army or "—"} | {commands_text or "—"} | {casts_text or "—"} |'
        )
        before_hp, before_gold, before_cells = wave["hp"], wave["gold"], wave["cells"]

        if escaped and first is None:
            e = min(escaped, key=lambda e: (leaks[e["id"]][0], e["id"]))
            enemy = e["id"]
            tick, hp, distance = leaks[enemy]
            last_hit = max(set(hits[enemy]), default=None)
            last_text = f', последнее попадание на t={last_hit[0] - start_tick} ({last_hit[2]})' if last_hit else ', попаданий не было'
            first = (f'Первая утечка — W{number}, t={tick - start_tick}, {e["type"]} #{enemy} с {hp} HP. '
                     f'Дистанция на предыдущем тике {distance:.2f} из 14{last_text}.')
        for e, spawn in rows:
            if e["type"] == "rift-warden":
                enemy = e["id"]
                if e["lethal"]:
                    end = deaths[enemy]
                    result = f'убит на t={end - start_tick}, TTK {end - spawn} тиков'
                elif e["leaked"]:
                    end, hp, _ = leaks[enemy]
                    result = f'утечка на t={end - start_tick} с {hp} HP'
                else:
                    result = f'остался жив с {e["remaining"]} HP'
                origins = "/".join(map(str, e["byOrigin"]))
                boss_line = f'Страж: {result}. Урон Direct/Burn/Reaction/Ability — {origins}.'
    yield ""
    yield first or "Утечек нет."
    if boss_line:
        yield boss_line
    if len(report["waves"]) < 8:
        yield f'Волны после {len(report["waves"])} не начаты.'


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("baseline", type=Path)
    parser.add_argument("current", type=Path)
    args = parser.parse_args()
    print("# BALANCE.1 — протоколы по волнам")
    print()
    print("¹ Снятые HP от Steam pair/intrinsic и Storm pair/intrinsic за волну.")
    print("² Тик относительно Start, центр, число целей и снятые HP.")
    print("Координаты башен указаны в клетках. TTK измеряется от первого snapshot с врагом до lethal event.")
    for title, directory in (("Исходный v2", args.baseline), ("После правки", args.current)):
        print(f"\n## {title}")
        for path in sorted(directory.glob("*.json")):
            print()
            print("\n".join(render(path.stem, path)))


if __name__ == "__main__":
    main()
