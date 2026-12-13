# Повторение проверки

Один рабочий checkout. Unity 6000.3.28f1 (8f082d2fe476), активная цель iOS, macOS 27.0.1 arm64, Apple M4 Pro, Metal. FFmpeg/libx264, cwebp, Node 24, sips и clang. Все вызовы Unity выполняются последовательно. Ниже команды Bash из корня проекта. Сначала сохранить свою работу и убедиться, что нет открытого Editor или другого прогона. Установка пакетов и сборка Player не нужны.

## До изменения эффекта

```bash
set -eu
e=Docs/review/ART.REWORK.StoneProjectile
d=$(mktemp -d)
branch=$(git branch --show-current)
cp Docs/review/ART.REWORK.EnemyGrounding/tests/{run,play.sh,audio.c} "$d/"
cp "$e/media.mjs" "$d/"
chmod +x "$d"/{run,play.sh}
clang "$d/audio.c" -framework CoreAudio -o "$d/audio"
git status -sb
ps -axo pid,comm | grep Unity || true
git switch --detach 06ca829
VEILWARD_STONE="$d/Baseline" "$d/run" Baseline play -testFilter StoneProjectilePlayModeTests
git diff --stat
```

Коммит `06ca829` добавляет к `e1eefc9` только регрессии и съёмку. После каждого запуска проверить изменения сериализации. В рабочем прогоне возвращали только побочные изменения изначально чистых Mobile_RPAsset, восьми материалов graybox, 14 материалов Battlefield (нормализация float и пробелов), Shade, TestTower, Battle и MainMenu. Проверить состояние своих файлов до переключения. Новая ветка для проверки не нужна.

## После изменения эффекта

```bash
git switch "$branch"
sips --resampleHeightWidth 256 384 ArtSource/InkAndLanterns/Masters/StoneProjectile.png --out "$d/roundtrip.png"
cmp "$d/roundtrip.png" Assets/_Game/Art/Textures/StoneProjectile.png
"$d/run" Reimport build Veilward.Editor.StoneProjectileArt.Import
"$d/run" Reimport2 build Veilward.Editor.StoneProjectileArt.Import
shasum -a 256 -c "$e/tests/roundtrip.sha256"
VEILWARD_STONE="$d/After" VEILWARD_STONE_VIDEO=1 "$d/run" After play -testFilter StoneProjectilePlayModeTests.StoneAttacks
VEILWARD_STONE_FLYER="$d/Solo" "$d/run" Solo play -testFilter StoneProjectilePlayModeTests.IsolatedFlyer
"$d/run" Focused edit -testFilter 'StoneProjectileTests;BasicProjectileTests;EnemyGroundingTests;InkBattleArtTests'
git diff --stat
```

Для съёмки After в исходном прогоне фильтром был весь класс StoneProjectilePlayModeTests, тогда он содержал два теста. Проверка IsolatedFlyer добавлена после просмотра первого прохода специально для отдельной демонстрации смещения на Летуне. Параметры импорта и материал после основной съёмки сохранились, из YAML убран завершающий пробел стандартной функцией проекта. Каждый запуск съёмки требует пустого каталога для CSV. Скрипт media.mjs проверяет совпадение координат, уровня, ID, тиков и числа врагов, а также скорость записей. Результат пишется рядом со скриптом в каталоги 20x9 и 16x10.

## Полные проверки

```bash
"$d/play.sh"
git diff --stat
"$d/run" EditMode edit
git diff --stat
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
python3 Scripts/verify_unity_test_results.py "$d"
git diff --check
git diff --check e1eefc9 HEAD
node "$d/media.mjs" "$d"
```

[Обёртка Unity](../ART.REWORK.EnemyGrounding/tests/run) запускает EditMode в batchmode и PlayMode в графическом Editor без флагов batchmode, nographics и отключения звука. Для PlayMode разблокирована консоль, системный выход MacBook Pro Speakers. [Наблюдатель](../ART.REWORK.EnemyGrounding/tests/play.sh) проверяет консоль, [CoreAudio](../ART.REWORK.EnemyGrounding/tests/audio.c) проверяет активность устройства и вывода процесса редактора без записи звука.

## Перепроверка приложенных XML

Папка tests содержит NUnit XML в gzip. Для публикации домашний каталог заменён на `~`. Несжатые оригиналы сохраняются локально в TestResults/Raw внутри каталога проверки. Отдельные прогоны Baseline, After, Solo и Focused не суммировать с полными наборами.

```bash
e=Docs/review/ART.REWORK.StoneProjectile
reports=$(mktemp -d)
for xml in "$e"/tests/*.xml.gz; do
    gzip -dc "$xml" > "$reports/$(basename "$xml" .gz)"
done
python3 Scripts/verify_unity_test_results.py "$reports"
shasum -a 256 -c "$e/tests/roundtrip.sha256"
```
