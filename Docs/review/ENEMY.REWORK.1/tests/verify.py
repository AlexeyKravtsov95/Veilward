"""Проверка из корня репозитория без изменения проекта, Python 3 и ffprobe."""
import csv
import gzip
import hashlib
from pathlib import Path
import subprocess
import xml.etree.ElementTree as ET

from PIL import Image

tests = Path(__file__).resolve().parent
gallery = tests.parent


def check(condition, message):
    if not condition:
        raise SystemExit(message)


for suite in ('Base', 'Pair', 'Layout', 'Pose', 'Checks', 'After', 'Edit', 'Graphical',
              'History', 'Review', 'EditFinal', 'PlayFinal'):
    xml = ET.fromstring(gzip.decompress((tests / (suite + '.xml.gz')).read_bytes()))
    total = int(xml.get('total'))
    check(total > 0 and total == int(xml.get('passed')), suite)
    check(all(int(xml.get(k)) == 0 for k in ('failed', 'skipped', 'inconclusive')), suite)
    print(suite, total)

check((tests / 'import-1.sha256').read_bytes() == (tests / 'import-2.sha256').read_bytes(), 'Import')
for line in (tests / 'import-2.sha256').read_text().splitlines():
    digest, filename = line.split('  ', 1)
    check(hashlib.sha256(Path(filename).read_bytes()).hexdigest() == digest, filename)

traces = list(csv.DictReader((tests / 'traces.csv').open()))
check(len(traces) == 20, 'Количество записей')
for row in traces:
    data = gzip.decompress((tests / (row['take'] + '.csv.gz')).read_bytes())
    check(hashlib.sha256(data).hexdigest() == row['before_sha256'] == row['after_sha256'], row)
    check(len(data.splitlines()) - 1 == int(row['rows']) > 0, row)
print('Rows', sum(int(row['rows']) for row in traces))

for aspect, height in [('20x9', 720), ('16x10', 1000)]:
    folder = gallery / ('cycle-' + aspect)
    poses = list(csv.reader((folder / 'poses.csv').open()))
    check(len(poses) == 20, folder)
    for name in ['shade', 'armored-shade', 'flyer', 'swarm', 'rift-warden']:
        frames = [row for row in poses if row[0] == name]
        check([row[-1][-1] for row in frames] == list('0102'), name)
        check(len({row[1] for row in frames}) == 1, name)
        for i in range(4):
            with Image.open(folder / f'{name}-{i}.png') as image:
                image.verify()
        for stage in ['before', 'after']:
            with Image.open(gallery / stage / f'{aspect}-{name}-1.webp') as image:
                check(image.size == (1600, height), image.filename)
    for language in ['Russian', 'English']:
        for stage in ['before', 'after']:
            for shot in ['50', 'inspect']:
                with Image.open(gallery / stage / f'{aspect}-{language}-armored-{shot}.webp') as image:
                    check(image.size == (1600, height), image.filename)

for aspect, size in [('16x10', (1600, 1000)), ('16x9', (1920, 1080))]:
    for shot in ['two-effects', 'history-Russian', 'history-English']:
        with Image.open(gallery / 'after' / f'{aspect}-{shot}.webp') as image:
            check(image.size == size, image.filename)

for filename, expected in [('battle-x1.mp4', '1600,720,30/1,1143'), ('battle-x2.mp4', '1600,720,30/1,574'),
                           ('armored-step.mp4', '960,624,15/2,36')]:
    movie = gallery / filename
    probe = subprocess.check_output(['ffprobe', '-v', 'error', '-select_streams', 'v:0',
                                    '-show_entries', 'stream=width,height,avg_frame_rate,nb_frames',
                                    '-of', 'csv=p=0', str(movie)], text=True)
    check(probe.strip() == expected, probe)
    print(movie.name, probe.strip())
