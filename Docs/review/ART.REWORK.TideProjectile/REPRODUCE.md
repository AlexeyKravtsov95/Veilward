# Повторение съёмки и проверок Tide

База `c0a69b30` после #191. Контрольный коммит `a1d1ea6d` содержит только спецификацию и тест съёмки поверх базы. Реализация и тесты `489cedf0`. Использован один checkout с его Library, Unity 6000.3.28f1 (8f082d2fe476), iOS target, Metal, macOS 27.0.1 arm64, Apple M4 Pro. Вспомогательные команды выполняются в Bash с Python 3.12, clang, Node 24, ffmpeg с libx264 и ffprobe.

## Запуск

Для проверки опубликованных PNG и видео из корня проекта выполнить `shasum -a 256 -c Docs/review/ART.REWORK.TideProjectile/tests/media.sha256` до пересъёмки. Новые кадры из Editor могут отличаться побайтно.

Выполнять Unity последовательно. Перед любым переключением проверить status и процессы, сохранить чужие изменения. Для повторной съёмки использовать свежий каталог, CSV кадров дописывается. [Runner](../ART.REWORK.EnemyGrounding/tests/run) работает в batchmode для EditMode и в графическом Editor для PlayMode. Он передаёт `-buildTarget iOS --burst-disable-compilation`. В рабочем прогоне использован `TestResults/TideRework`, контрольный запуск назывался Probe, затем каталог и XML переименованы в Baseline.

```bash
set -eu
git status -sb
ps -axo pid,comm | grep Unity || true
branch=$(git branch --show-current)
d=$(mktemp -d)
e=Docs/review/ART.REWORK.TideProjectile
cp Docs/review/ART.REWORK.EnemyGrounding/tests/{run,play.sh,audio.c} "$d/"
chmod +x "$d"/{run,play.sh}
clang "$d/audio.c" -framework CoreAudio -o "$d/audio"
git switch --detach a1d1ea6d
VEILWARD_TIDE="$d/Baseline" "$d/run" Baseline play -testFilter TideProjectilePlayModeTests
git diff --stat
```

Перед следующим запуском сверить diff. В этой сессии Unity обновляла сериализацию Mobile_RPAsset. Полный EditMode также пересобрал Battle, MainMenu, Shade, TestTower и восемь материалов. PlayMode обновил 14 материалов Battlefield и GrayboxTower. Только побочные изменения изначально чистых файлов возвращены к исходным байтам. Не использовать общий reset, clean или stash.

```bash
git switch "$branch"
"$d/run" Reimport build Veilward.Editor.TideProjectileArt.Import
shasum -a 256 -c "$e/tests/roundtrip.sha256"
shasum -a 256 -c Docs/review/ART.REWORK.{FlameProjectile,StoneProjectile}/tests/roundtrip.sha256
"$d/run" Focused edit -testFilter 'TideProjectileTests;BasicProjectileTests;StoneProjectileTests;FlameProjectileTests;EnemyGroundingTests;InkBattleArtTests'
VEILWARD_TIDE="$d/After" VEILWARD_TIDE_VIDEO=1 "$d/run" After play -testFilter 'TideProjectilePlayModeTests;BasicProjectilePlayModeTests;StoneProjectilePlayModeTests;FoxFirePlayModeTests'
node "$e/media.mjs" "$d"
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
"$d/run" EditMode edit
git diff --stat
ioreg -n Root -d1 | grep IOConsoleUsers
system_profiler SPAudioDataType | grep -B3 'Default Output Device'
"$d/play.sh"
git diff --stat
git diff --check
git diff --check c0a69b30 HEAD
```

Полный графический запуск использует [наблюдатель сессии](../ART.REWORK.EnemyGrounding/tests/play.sh) и [CoreAudio](../ART.REWORK.EnemyGrounding/tests/audio.c). Для проверки ожидаются `1,1,0,1,1,1` в интервале NUnit. На старте и выходе Editor возможны нули. Перед упаковкой XML домашний путь заменён на `~`. Верификация как оригиналов, так и опубликованных копий выполняется строго штатным скриптом.

```bash
reports=$(mktemp -d)
for name in Baseline Focused After EditMode PlayMode; do
  python3 Scripts/verify_unity_test_results.py "$d/$name.xml"
  gzip -dc "$e/tests/$name.xml.gz" > "$reports/$name.xml"
done
python3 Scripts/verify_unity_test_results.py "$reports"
```

## Откуда берутся числа

- [Сценарии](../../../Assets/_Game/Tests/PlayMode/TideProjectilePlayModeTests.cs) задают расстановку через тестовую контрольную точку с 900 золотыми. Враги, их движение, выстрелы, реакции и экономические события создаются штатным Battle. Для совместного залпа используется седьмая волна Святилища с двумя выборами после старта. Кадры отдельных эпизодов получены через `AdvanceFrame`, затем `LateUpdate` и `ScreenCapture.CaptureScreenshotAsTexture`. У видео работает настоящий Update, `Time.captureFramerate = 60`. Видеозапись не измеряет FPS.
- CSV в пикселях от верхнего левого угла. Для наземной модели тест находит рисунок на опоре EnemyRoad в момент атаки, для Летуна берёт корпус по ID. Дальше используется тот же SpriteRenderer. При смертельном попадании фиксируется начало Death. В lost на третьем тике полёта команда Печати убирает цель, за эталон берётся последний живой центр.
- В старом эффекте координата контакта вычисляется по противоположным узлам 0 и 8 линии ряби. В новом берётся середина диагонали прямоугольника всплеска с UV (0,75, 0) в фактическом меше. Для остальных фаз берётся позиция головы. Ошибка контакта измеряет геометрию, яркость пикселей в неё не входит. [Скрипт](media.mjs) сравнивает ID, уровни, тики, координаты тел, живые цели, число врагов, убийства, HP Сердца и золото. Метки наносит только на диагностические копии.
- Для графических счётчиков используется один и тот же остановленный эпизод Святилища после L3. На фазу пропускаются четыре кадра, следующие десять проб берутся из UnityStats и списка включённых Renderer. В столбцах tideUploads и frame повторена запись первого кадра фазы. Ноль на контроле означает отсутствие меша Tide. Старые LineRenderer обновлялись отдельно.
- CPU и managed allocations измерены вокруг Play, Advance и отправки мешей на основном потоке. На цикл приходится залп и 13 шагов по 1/30 с. Десять прогревочных циклов, затем семь серий по 50 циклов. Замеры исключают симуляцию, GPU, захват и запись CSV. 550 отправок в серии соответствуют 11 непустым кадрам на залп, включая вылет. Пустая очистка не отправляет геометрию. Память атласа даёт Profiler.GetRuntimeMemorySizeLong в Editor.
