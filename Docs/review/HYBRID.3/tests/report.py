"""Запуск без -O. Читает журналы по волнам и строит таблицы для ревью."""
import csv
import hashlib
from collections import Counter, defaultdict
from pathlib import Path
from statistics import median

root = Path(__file__).resolve().parents[1]
data = root / 'data'
if not __debug__:
    raise RuntimeError('Запустить без -O')
maps = 'EightWaveAbilityBossV3 BridgeBetweenIslandsV2 Observatory WindGarden MistTerraces MoonlitRuins StormPass SunkenArchive CrimsonGate LastSeal'.split()
names = 'Святилище|Мост между островами|Обсерватория|Сад ветров|Туманные террасы|Лунные руины|Грозовой перевал|Затопленный архив|Алые врата|Последняя печать'.split('|')
letters = dict(zip('lantern_gift far_sight pact breach wide_seal resolve'.split(), 'ABCDEF'))


def read(path):
    with path.open(encoding='utf-8') as f:
        return list(csv.DictReader(f))


def group(name):
    result = defaultdict(list)
    for row in read(data / (name + '.csv')):
        k = (int(row['map']), row['series'], row['choice'], row['plan'], row['position'], row['cast'])
        result[k].append(row)
    for k, run in result.items():
        assert [int(r['wave']) for r in run] == list(range(1, len(run) + 1)), k
        assert run[-1]['phase'] in ('Victory', 'Defeat'), k
        assert all(int(r['remaining']) >= 0 for r in run)
        if k[1] == 'choice':
            assert all(r['active'] == (k[2] if int(r['wave']) > (4 if k[0] == 1 else 3) else '') for r in run)
    return result


def totals(runs):
    ends = [v[-1] for v in runs]
    return len(ends), sum(r['phase'] == 'Victory' for r in ends), sum(r['stars'] == '3' for r in ends)


def first(run):
    return next(((r['wave'], r['leaks'].split()[0]) for r in run if r['leaks']), None)


def spent(run):
    return sum(int(r['startGold']) - int(r['remaining']) for r in run)


def fmt(value):
    return f'{value:g}'.replace('.', ',')


def describe(label, runs):
    leaks = [first(v) for v in runs if first(v)]
    waves = Counter(w for w, _ in leaks)
    loss = ' · '.join(f'{w}×{n}' for w, n in sorted(waves.items())) or '—'
    hp = fmt(median(int(s.split('=')[1]) for _, s in leaks)) if leaks else '—'
    n, won, full = totals(runs)
    costs = fmt(median(map(spent, runs)))
    left = fmt(median(int(v[-1]['remaining']) for v in runs))
    casts = [int(c) for run in runs for r in run for c in r['casts'].split()]
    gap = fmt(median(int(v[-1]['gap100']) for v in runs) / 100)
    print(f'| {label} | {n} | {won} | {full} | {loss} | {hp} | {costs} | {left} | {len(casts)} | {gap} |')


runs = group('attribution')
hold = group('holdout')
tests = group('factors')
assert (len(runs), len(hold), len(tests)) == (2200, 730, 176)
assert len(list((root / 'control').glob('*.csv'))) == 22
for path in (root / 'control').glob('*.csv'):
    assert path.read_bytes() == (root.parent / 'HYBRID.2/data' / path.name).read_bytes(), path
    if path.name.startswith('isolated'):
        assert path.read_bytes() == (root.parent / 'HYBRID.1/P2' / path.name).read_bytes()
        for v in (5, 6):
            assert path.read_bytes() == (data / path.name.replace('isolated', f'isolated-v{v}')).read_bytes()
        continue
    idx = maps.index(path.stem.split('-')[1]) + 1
    for row in read(path):
        actual = runs[idx, 'before', '', row['plan'], row['position'], row['cast']][int(row['wave'])-1]
        assert all(actual[k] == v for k, v in row.items()), (path, row)
for v in (5, 6, 7):
    isolated = read(data / f'isolated-v{v}.csv')
    assert len(isolated) == 36 and all(r['controlHp'] == '20' for r in isolated)
    assert Counter(r['stars'] for r in isolated) == {'3': 30, '2': 4, '0': 2}
    assert sum(r['controlPosition'] != '0' for r in isolated) == 3
assert totals(v for k, v in runs.items() if k[1] == 'before') == (440, 434, 381)
assert totals(v for k, v in runs.items() if k[1] == 'spend') == (440, 440, 408)
assert totals(v for k, v in runs.items() if k[1] == 'choice') == (1320, 1320, 1239)
assert totals(v for k, v in hold.items() if k[1] == 'turn') == (480, 401, 255)
assert totals(v for k, v in hold.items() if k[1] == 'fringe') == (240, 151, 73)
for k, run in runs.items():
    if k[1] != 'choice':
        continue
    idx = 4 if k[0] == 1 else 3
    for a, b in zip(run[:idx], runs[k[0], 'spend', '', *k[3:]]):
        assert all(a[t] == b[t] for t in a if t not in ('series', 'choice')), k
    assert int(run[idx]['startGold']) - int(run[idx-1]['endGold']) == (40 if k[2] == 'lantern_gift' else 0)
assert len((root / 'tests/read.sha256').read_text().splitlines()) == 14
assert (root / 'tests/read.sha256').read_bytes() == (root / 'tests/write.sha256').read_bytes()
for line in (root / 'tests/read.sha256').read_text().splitlines():
    digest, filename = line.split()
    assert hashlib.sha256((root / 'tests/cold' / filename).read_bytes()).hexdigest() == digest

print('# Кампания HYBRID.3 · сводка из CSV\n')
print('Каждая строка выбора повторяет 11 планов × 4 позиции с расходом остатка. Финал объединяет все три предложения на тех же волнах, без подбора лучшего ответа. В столбце пропусков указана волна × число боёв. ОЗ первого пропущенного врага, сумма покупок, остаток перед финалом и запас пути в последней волне даны медианами. Печать разрешена с тика 120 каждой волны. Указано число применений, точные тики и покупки по волнам есть в [журнале](data/attribution.csv). [Метод и ограничения](BALANCE.md).')
for i, title in enumerate(names, 1):
    print(f'\n## {i}. {title}\n')
    print('| Набор | n | Победы | 3★ | Пропуски | ОЗ | Покупки | Остаток | Печать | Запас |')
    print('|---|---:|---:|---:|---|---:|---:|---:|---:|---:|')
    current = {k:v for k,v in runs.items() if k[0] == i}
    for series, label in [('before', '#195'), ('spend', 'С докупкой')]:
        describe(label, [v for k,v in current.items() if k[1] == series])
    ids = list(dict.fromkeys(k[2] for k in current if k[2]))
    assert len(ids) == 3
    for id_ in ids:
        vs = [v for k,v in current.items() if k[2] == id_]
        assert len(vs) == 44
        describe(letters[id_], vs)
    final = {k:v for k,v in current.items() if k[1] == 'choice'}
    describe('Финал', list(final.values()))
    if i == 9:
        for key in ['opening', 'swarm', 'flyers', 'combined']:
            describe(key, [v for k,v in tests.items() if k[1] == key])
    print()
    for prefix in ('GSG', 'F'):
        k, v = next((k,v) for k,v in final.items() if k[3].startswith(prefix) and v[-1]['stars'] == '3')
        print(f'- 3★ у `{k[3]}`, позиция {k[4]}, {letters[k[2]]}. Расход {spent(v)}, перед финалом {v[-1]["remaining"]}. Печать на тиках '+', '.join(r['casts'].replace(' ', ', ') for r in v if r['casts'])+'.')
print('\n## Контроль вне подбора\n')
print('Победы / 3★. Две соседние расстановки, по восемь планов. На периферии одна расстановка и три режима Печати. [Все волны](data/holdout.csv) · [Клетки](data/layouts.csv)\n')
print('| Карта | Без Печати, 16 | Тик 90, 16 | Тик 210, 16 | Повороты, 48 | Периферия, 24 | Один Tide, 1 |')
print('|---|---:|---:|---:|---:|---:|---:|')
for i, title in enumerate(names, 1):
    def score(label, cast=None):
        n,w,s = totals(v for k,v in hold.items() if k[0] == i and k[1] == label and (cast is None or k[5] == str(cast)))
        assert n == (16 if cast is not None else {'turn':48,'fringe':24,'single':1}[label])
        return f'{w}/{s}'
    print('| ' + ' | '.join([title, *(score('turn', c) for c in (0,90,210,None)), score('fringe'), score('single')]) + ' |')
print('\n## Шесть поражений от Стража на #195\n')
print('| План | Позиция | Остаток до | ОЗ Стража | Новые покупки перед финалом | Остаток после | Звёзды |')
print('|---|---:|---:|---:|---|---:|---:|')
for k,v in runs.items():
    if k[1] != 'before' or v[-1]['phase'] != 'Defeat':
        continue
    a = v[-1]
    b = runs[10,'spend','',*k[3:]][-1]
    assert k[0] == 10 and b['phase'] == 'Victory'
    print(f'| {k[3]} | {k[4]} | {a["remaining"]} | {a["leaks"].split("=")[-1]} | {b["commands"]} | {b["remaining"]} | {b["stars"]} |')
print('\n## Время встроенного попадания\n')
print('Медиана от команды звука до первого видимого кадра эффекта в миллисекундах игрового времени.\n')
print('| Серия | Скорость | Эффект | Пар | мс |')
print('|---|---:|---|---:|---:|')
for side in ('before','after'):
    events = defaultdict(dict)
    for row in read(root / side / 'audio.csv'):
        k = tuple(row[a] for a in ('speed','kind','trigger','tick','seq'))
        assert row['event'] not in events[k]
        events[k][row['event']] = float(row['seconds'])
    for speed in ('1','2'):
        for kind in ('Steam','Storm'):
            delays = [v['visual'] - v['sound'] for k,v in events.items() if k[:3] == (speed,kind,'Intrinsic')]
            assert delays and (all(d == 0 for d in delays) if side == 'after' else min(delays)>0)
            print(f'| {side} | ×{speed} | {kind} | {len(delays)} | {median(delays)*1000:.1f} |')

print('\n## Альтернативы без Gale и Stone\n')
print('Три независимых плана FT1FTFT, FTeTTF и FTFTFTFT у поворотов. На карту 18 попыток. Для каждой приведён первый пример 3★ в порядке журнала. Указаны порог применения Печати по волне и тики состоявшихся применений за весь бой.\n')
print('| Карта | Победы | 3★ | План | p | Выбор | Порог | Расход | Остаток | Запас | Тики |')
print('|---|---:|---:|---|---:|---|---:|---:|---:|---:|---|')
for i, title in enumerate(names, 1):
    ft = {k:v for k,v in hold.items() if k[0] == i and k[1] == 'turn' and not set(k[3]).intersection('GS')}
    n, wins, stars = totals(ft.values())
    assert n == 18 and stars > 0
    k, v = next((k,v) for k,v in ft.items() if v[-1]['stars'] == '3')
    assert all(not cmd.startswith(('G(', 'S(')) for row in v for cmd in row['commands'].split())
    ticks = ', '.join(c for row in v for c in row['casts'].split()) or '—'
    gap = fmt(int(v[-1]['gap100'])/100)
    print(f'| {title} | {wins} | {stars} | {k[3]} | {k[4]} | {letters[k[2]]} | {k[5]} | {spent(v)} | {v[-1]["remaining"]} | {gap} | {ticks} |')

print('\n## Эффект относительно парного контроля с докупкой\n')
print('Суммарные изменения за 44 боя для каждой карты и каждого эффекта. Получено — изменение общего дохода, включая дар и награды. Урон — прямой после брони. Покрытие — изменение суммы отсчётов по всем башням перед финалом. Цели — изменение числа попаданий Печати. Результат включает сдвиги покупок, прицеливания и времени убийств.\n')
print('| Карта | Выбор | Получено | Потрачено | Урон | Снято ОЗ | Покрытие | Цели | 3★ |')
print('|---|---|---:|---:|---:|---:|---:|---:|---:|')
for i, title in enumerate(names, 1):
    ids = list(dict.fromkeys(k[2] for k in runs if k[0] == i and k[1] == 'choice'))
    for id_ in ids:
        pairs = [(v, runs[i,'spend','',*k[3:]]) for k,v in runs.items() if k[:3] == (i,'choice',id_)]
        assert len(pairs) == 44
        def delta(f):
            return sum(f(v) - f(ref) for v,ref in pairs)
        gold = delta(lambda v: spent(v) + int(v[-1]['endGold']) - int(v[0]['startGold']))
        metrics = [gold, delta(spent)]
        for field in ('direct', 'applied', 'coverage', 'hits', 'stars'):
            if field == 'stars':
                metrics.append(delta(lambda v: v[-1]['stars'] == '3'))
            elif field == 'coverage':
                metrics.append(delta(lambda v: sum(map(int, v[-1]['coverage'].split()))))
            else:
                metrics.append(delta(lambda v: sum(int(row[field]) for row in v)))
        print(f'| {title} | {letters[id_]} | ' + ' | '.join(f'{x:+d}' if x else '0' for x in metrics) + ' |')
