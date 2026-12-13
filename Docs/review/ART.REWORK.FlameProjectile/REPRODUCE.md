# Как повторить проверку Flame

[Проверка одной записи меша за кадр после ревью #191](Batching/README.md#повторение). Для воспроизведения первичных замеров ниже версия нового эффекта до оптимизации — `74f34e26`. В текущей ветке измеряется уже оптимизированный вариант.

Команды выполнялись из корня проекта в одном checkout с его Library. macOS 27.0.1 arm64, Apple M4 Pro, Metal, Unity 6000.3.28f1 (8f082d2fe476), цель iOS. Использованы Bash, clang, Node 24, ffmpeg 9 с libx264, ffprobe, cwebp и Python 3.12. [Скрипт запуска](../ART.REWORK.EnemyGrounding/tests/run) запускает графический PlayMode, EditMode работает в batchmode. Прогоны Unity строго последовательны.

## Контрольная съёмка

При разработке кадры снимались до правок Battle. Для повтора с готовой ветки можно временно перейти на `a759ed7b`. Это тесты и спецификация поверх `283847bc`. Сначала проверить status и процессы, сохранить чужую работу. После каждого запуска проверить diff. У каждого прогона должен быть свежий каталог, поскольку данные кадров дописываются в CSV.

```bash
set -eu
git status -sb
ps -axo pid,comm | grep Unity || true
branch=$(git branch --show-current)
d=$(mktemp -d)
e=Docs/review/ART.REWORK.FlameProjectile
cp Docs/review/ART.REWORK.EnemyGrounding/tests/{run,play.sh,audio.c} "$d/"
chmod +x "$d"/{run,play.sh}
clang "$d/audio.c" -framework CoreAudio -o "$d/audio"
git switch --detach a759ed7b
VEILWARD_FOX="$d/Baseline" "$d/run" Baseline play -testFilter FoxFirePlayModeTests
git diff --stat
```

В рабочей съёмке Unity меняла сериализацию Mobile_RPAsset. Полный EditMode также пересобрал Battle, MainMenu, Shade, TestTower и материалы AttackBeam, GrayboxShade, GrayboxTower, GrayboxTowerPreview, HealthBackground, HealthFill, RangePreview и ReactionEffect. PlayMode обновил сериализацию 14 материалов Battlefield и GrayboxTower. Все эти файлы были чистыми до запуска. Восстановлены только побочные правки Editor, перед следующим прогоном сверялся diff.

## Пересборка и повторная съёмка

[Исходник и запрос](../../../ArtSource/InkAndLanterns/FlameProjectile.md) · [Сценарий Play Mode](../../../Assets/_Game/Tests/PlayMode/FoxFirePlayModeTests.cs). Для первой генерации артефактов и для повторной проверки выполнялся один и тот же метод импорта.

```bash
git switch "$branch"
"$d/run" Reimport build Veilward.Editor.FlameProjectileArt.Import
shasum -a 256 -c "$e/tests/roundtrip.sha256"
shasum -a 256 -c Docs/review/ART.REWORK.StoneProjectile/tests/roundtrip.sha256
"$d/run" Focused edit -testFilter 'FlameProjectileTests;StoneProjectileTests;BasicProjectileTests;EnemyGroundingTests;InkBattleArtTests'
VEILWARD_FOX="$d/After" VEILWARD_FOX_VIDEO=1 "$d/run" After play -testFilter 'FoxFirePlayModeTests;StoneProjectilePlayModeTests;ProductionFlameProjectilePlayModeTests;BossPlayModeTests'
node "$e/media.mjs" "$d"
```

[Обработка](media.mjs) пересоздаёт файлы в этом каталоге. Она проверяет 112 пар, замеры, трассы ×1/×2 и число декодированных кадров. Диагностические метки наносятся только на копии фрагментов после съёмки. Проекции записаны в пикселях от левого верхнего угла. В старом эффекте за позицию бралась опора средней линии Arrival impact с компенсацией смещения первого узла на 0,07. В новом используется среднее противоположных вершин прямоугольника вспышки, выбранного по UV и позиции головы. У живой цели сравнение идёт с центром bounds корпуса. Тест находит модель на опоре EnemyRoad в момент выстрела, у Летуна по ID, и сохраняет именно этот спрайт до контакта. При смертельном попадании зафиксирована координата начала Death.

## Полные проверки

Запускать PlayMode при разблокированной консоли с аудиовыходом. [Наблюдатель](../ART.REWORK.EnemyGrounding/tests/play.sh) проверяет консоль и [CoreAudio](../ART.REWORK.EnemyGrounding/tests/audio.c) во время прогона. Ожидаемые значения `console,login,locked,alive,deviceRunning,unityOutput` в интервале NUnit равны `1,1,0,1,1,1`.

```bash
"$d/run" EditMode edit
git diff --stat
ioreg -n Root -d1 | grep IOConsoleUsers
system_profiler SPAudioDataType | grep -B3 'Default Output Device'
"$d/play.sh"
git diff --stat
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
reports=$(mktemp -d)
for name in Baseline Focused After EditMode PlayMode; do
  python3 Scripts/verify_unity_test_results.py "$d/$name.xml"
  gzip -dc "$e/tests/$name.xml.gz" > "$reports/$name.xml"
done
python3 Scripts/verify_unity_test_results.py "$reports"
git diff --check
git diff --check 283847bc HEAD
```

XML опубликованы целиком с заменой локального домашнего пути на `~`. Исходные XML и необработанные кадры рабочих прогонов находятся в локальном TestResults/FlameRework.
