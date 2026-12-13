# Повторение проверки

Один checkout, Unity 6000.3.28f1 (8f082d2fe476), macOS 27.0.1 arm64, Apple M4 Pro, Metal, iOS как активная платформа редактора. Команды для Bash из корня проекта. Использованы установленные Node 24, FFmpeg с libx264, CairoSVG, clang и CoreAudio. Пакеты проекта не менялись.

## Два состояния

Проверить `git status -sb`, отсутствие открытого Editor проекта и других прогонов. До переключения сохранить собственную работу. Новый checkout не нужен. При пересериализации проверить `git diff` после выхода Unity. В рабочем прогоне возвращали только побочные изменения изначально чистых Mobile_RPAsset, материалов, базовых Shade и TestTower и сцен Battle и MainMenu. Не переносить изменения сериализации между этапами.

```bash
set -eu
e=Docs/review/ART.REWORK.EnemyGrounding
d=$(mktemp -d)
branch=$(git branch --show-current)
cp "$e/tests/"{run,play.sh,audio.c} "$d"
chmod +x "$d"/{run,play.sh}
clang "$d/audio.c" -framework CoreAudio -o "$d/audio"
git status -sb
ps -axo pid,comm | grep Unity || true
git switch --detach d6f8edf
VEILWARD_GROUNDING="$d/Baseline" "$d/run" Baseline play -testFilter 'EnemyGroundingPlayModeTests.CampaignRoads'
git diff --stat
```

Коммит `d6f8edf` добавляет к #187 только условия контроля и тест для съёмки. В исходном прогоне сначала проверили синхронизацию четырёх моделей после постройки. Только кадры с ожиданием LateUpdate вошли в сравнение. После проверки побочной пересериализации вернуться в ветку и выполнить команды последовательно.

```bash
git switch "$branch"
"$d/run" Build build Veilward.Editor.InkBattleArtBuilder.RebuildGroundEnemies
shasum -a 256 -c "$e/tests/prefabs.sha256"
"$d/run" Rebuild build Veilward.Editor.InkBattleArtBuilder.RebuildGroundEnemies
shasum -a 256 -c "$e/tests/prefabs.sha256"
"$d/run" Validate build Veilward.Editor.IosBuild.ValidateProject
"$d/run" Focused edit -testFilter 'EnemyGroundingTests;InkBattleArtTests;HybridProjectileTests;BasicProjectileTests;ProductionFlameProjectileTests'
"$d/run" EditMode edit
git diff --stat
```

После проверки и возврата побочных записей EditMode запустить съёмку. Для полного PlayMode требуется разблокированный сеанс с аудиовыходом. [Обёртка](tests/run) запускает графический редактор без batchmode, nographics и отключения звука. [Наблюдатель](tests/play.sh) проверяет консоль через ioreg, [аудиопроба](tests/audio.c) читает флаги устройства и процесса Unity без записи звука.

```bash
VEILWARD_GROUNDING="$d/After" VEILWARD_GROUND_CLIP=1 "$d/run" After play -testFilter 'EnemyGroundingPlayModeTests'
"$d/play.sh"
python3 Scripts/verify_unity_test_results.py "$d"
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
git diff --check
git diff --check 35f5946 HEAD
node "$e/compare.mjs" "$d"
```

В каталоге `$d/pack` появятся парные кадры, проекции и видео. Скрипт проверяет совпадение записей состояния и проекций дороги, пути и летуна. На вход идут PNG из Game View, а также CSV с результатами Camera.WorldToScreenPoint для вершин дороги, точек пути, pivot и точки на один пиксель рисунка выше pivot. Маркеры строятся после съёмки. Высота видимой опоры независимо вычисляется из исходного PNG и pivot в meta. Размер кадра не влияет на позу камеры. Маршрут, расстановку и шаг времени задаёт [PlayMode-тест](../../../Assets/_Game/Tests/PlayMode/EnemyGroundingPlayModeTests.cs).

## Проверка отчётов из PR

В опубликованных NUnit XML домашний каталог заменён на `~`. Несжатые оригиналы сохранены локально в `TestResults/Raw` внутри этой папки. Диагностические запуски хранятся отдельно и не входят в итоговые суммы.

```bash
e=Docs/review/ART.REWORK.EnemyGrounding
reports=$(mktemp -d)
for xml in "$e"/tests/*.xml.gz; do
    gzip -dc "$xml" > "$reports/$(basename "$xml" .gz)"
done
python3 Scripts/verify_unity_test_results.py "$reports"
shasum -a 256 -c "$e/tests/prefabs.sha256"
```
