# Повторение съёмки и проверок

Команды выполнялись из корня проекта в одном checkout на macOS с Unity 6000.3.28f1 (8f082d2fe476), активной платформой iOS, Metal и Mobile_RPAsset. Для Game View и продвижения музыкальных клипов нужен активный разблокированный графический сеанс. Использованы Bash, CairoSVG 2.9.0 и ffmpeg. В Unity-проект зависимости не добавляются.

Перед запуском проверить `git status` и процессы Unity. Для повторения контроля на готовом PR нужны чистые 18 префабов и меш. Исторический контроль использует только их сохранённые байты, оставляя тесты и остальные файлы текущими. На время съёмки не запускать сборщики. В первом прогоне до изменения ресурсов обнаружено, что захват в конце кадра требует дождаться синхронизации модели через LateUpdate. В повторной съёмке выбор перенесён на Tide, поскольку штатная панель на 16:10 закрывала Stone. В отчёт входят обе успешные съёмки с одинаковым тестом.

```bash
set -eu
d=$(mktemp -d)
e=Docs/review/ART.REWORK.Foundations
cat > "$d/run" <<'RUN'
#!/bin/bash
set -eu
d=$(dirname "$0")
id="$1"
mode="$2"
shift 2
case "$mode" in
play) opts=(-runTests -testPlatform PlayMode -screen-width 1600 -screen-height 900 -testResults "$d/$id.xml");;
edit) opts=(-batchmode -nographics -runTests -testPlatform EditMode -testResults "$d/$id.xml");;
build) opts=(-batchmode -nographics -quit -executeMethod);;
esac
caffeinate -dis /Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation -logFile "$d/$id.log" "${opts[@]}" "$@"
if [ "$mode" != build ]; then head -2 "$d/$id.xml" | cut -c1-370; fi
RUN
cat > "$d/capture" <<'CAPTURE'
#!/bin/bash
set -eu
d=$(dirname "$0")
export VEILWARD_FOUNDATIONS="$d/$1"
export VEILWARD_OBSERVATORY_CELLS="$d/$1"
export VEILWARD_OBSERVATORY_HEART_CAPTURE_DIR="$d/$1-wave"
export VEILWARD_OBSERVATORY_HEART_CAPTURE_PROFILES=1
"$d/run" "$1" play -testFilter 'BattlefieldHybridPlayModeTests.Foundations_Preview;ObservatoryHeartArmillaryPlayModeTests.Observatory_TouchBuild;ObservatoryHeartArmillaryPlayModeTests.Observatory_MapToBattle'
CAPTURE
cat > "$d/control.sh" <<'CONTROL'
#!/bin/bash
set -eu
d=$(dirname "$0")
files=(Assets/_Game/Art/Models/InkFlameFoundation.asset Assets/_Game/Prefabs/InkAndLanterns/*[123].prefab)
mkdir -p "$d/owned"
for f in "${files[@]}"; do cp "$f" "$d/owned/$(basename "$f")"; done
return_assets() {
  for f in "${files[@]}"; do cp "$d/owned/$(basename "$f")" "$f"; done
}
trap return_assets EXIT
for f in "${files[@]}"; do git show "52b9322:$f" > "$f"; done
"$d/capture" Baseline
CONTROL
cat > "$d/hash" <<'HASH'
#!/bin/bash
set -eu
shasum -a 256 ArtSource/InkAndLanterns/Tower_Foundation.svg Assets/_Game/Art/{Materials/InkAndLanterns/MAT_Tower_Foundation.mat,Shaders/InkFoundation.shader,Textures/Tower_Foundation_BaseColor_256.png,Models/InkFlameFoundation.asset}{,.meta} Assets/_Game/Prefabs/InkAndLanterns/*[123].prefab{,.meta}
HASH
chmod +x "$d"/{run,capture,control.sh,hash}
"$d/control.sh"
cairosvg ArtSource/InkAndLanterns/Tower_Foundation.svg -o "$d/stone.png"
cmp "$d/stone.png" Assets/_Game/Art/Textures/Tower_Foundation_BaseColor_256.png
for n in 1 2; do
  "$d/run" "Rebuild-$n" build Veilward.Editor.InkBattleArtBuilder.RebuildFoundations
  "$d/hash" > "$d/round-$n.sha256"
done
diff -u "$d/round-1.sha256" "$d/round-2.sha256"
"$d/run" Focused edit -testFilter 'InkBattleArtTests;ObservatoryMissionTests;BattleEnvironmentTests.Art105'
"$d/run" ValidateFinal build Veilward.Editor.IosBuild.ValidateProject
VEILWARD_OBSERVATORY_SWARM_CLIP="$d/clip" "$d/capture" After
"$d/run" EditMode edit
"$d/run" PlayMode play
python3 Scripts/verify_unity_test_results.py "$d"
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
git diff --check
bash "$e/compare.sh" "$d" "$d/pack"
ffmpeg -v error -framerate 15 -i "$d/clip/frame-%03d.png" -c:v libx264 -threads 3 -crf 16 -pix_fmt yuv420p -movflags +faststart "$d/pack/observatory.mp4"
```

После правки SVG для обновления текстуры указать в `-o` путь PNG проекта. Меню редактора — **VEILWARD → Ink and Lanterns → Rebuild tower foundations**. При повторении сверять изменения после каждого запуска. Unity автоматически пересериализует Mobile_RPAsset и некоторые материалы. Полный EditMode выполняет в том числе пересборку сцен, Shade и TestTower. В рабочем прогоне после выхода редактора возвращены только побочные изменения файлов, чистых до запуска. Вызовы шли последовательно. Папки прошлых проверок и файлы владельца не использовались.

## Полный повтор для PR #187

В исходном checkout на `da10a93` использован скрипт запуска из первого блока. Выполните строки первого блока до закрывающего маркера `RUN` включительно, затем команды ниже. Сеанс macOS должен быть разблокирован, графический Editor проекта закрыт. Фильтр тестов, пакетный режим, отключение звука и переменные захвата кадров не применялись.

```bash
chmod +x "$d/run"
"$d/run" PlayMode play
python3 Scripts/verify_unity_test_results.py "$d/PlayMode.xml"
```

Во время прогона каждые три секунды проверяли состояние сеанса через `ioreg -n Root -d1`. Для активной консоли использовали `kCGSSessionOnConsoleKey` и `kCGSessionLoginDoneKey`, для блокировки — `CGSSessionScreenIsLocked`. В отдельном процессе раз в секунду читали свойства CoreAudio через `AudioObjectGetPropertyData`. [Отсчёты за время тестов](tests/audio-output.csv) содержат время в UTC и следующие значения.

| Поле | Источник |
| --- | --- |
| processFound | Для PID Unity Editor получен объект CoreAudio через `kAudioHardwarePropertyTranslatePIDToProcessObject` |
| runningOutput | `kAudioProcessPropertyIsRunningOutput` этого процесса |
| defaultDeviceAlive | `kAudioDevicePropertyDeviceIsAlive` для `kAudioHardwarePropertyDefaultOutputDevice` |
| defaultDeviceRunning | `kAudioDevicePropertyDeviceIsRunningSomewhere` того же устройства |
| sampleRate | `kAudioDevicePropertyNominalSampleRate`, Гц |

CoreAudio показывает активность потока. Наличие музыкального сигнала подтверждают [штатные проверки Unity](../../../Assets/_Game/Tests/PlayMode/MusicIntegrationPlayModeTests.cs). `Ar1b02` проверяет буферы `AudioRenderer` обеих тем до и после паузы на стыках цикла. `Ar1b03` и `Ar1b04` проверяют движение воспроизведения в реальном времени. [And2_03](../../../Assets/_Game/Tests/PlayMode/AndroidCompatibilityPlayModeTests.cs) проверяет продвижение позиции после смены конфигурации звука и возобновления игры.

## Предыдущие контрольные запуски аудиотестов

Для проверки на `52b9322` в том же checkout временно вернули байты 18 префабов, меша, сборщика и двух тестовых файлов. Новые материал, PNG, шейдер и их meta на это время убрали из Assets. Перед запуском проверили `git diff --exit-code 52b9322 -- Assets ProjectSettings Packages`. По завершении восстановили файлы разработки через trap. Вторая и третья команды ниже запускались уже с новыми основаниями. Каждый тестовый прогон независим, при отказе Unity возвращает 2.

```bash
filter='And2_03_AudioConfigurationChangeRecoversActivePlaybackAndPreservesPauseAndPrefs;Ar1b03_InterruptedCrossfadeRapidReversalsAndPauseResumePreserveGainContinuity;Ar1b03_SceneRoutingSingleOwnerCrossfadeAndWaveContinuity;Ar1b04_PauseBackgroundFocusLossTwoXAndResultDucking'
"$d/run" AudioBase play -testFilter "$filter"
"$d/run" AudioBatch play -testFilter "$filter" -batchmode
"$d/run" AudioHeadless play -testFilter "$filter" -batchmode -nographics
```

## Проверка приложенных файлов без запуска редактора

В опубликованных отчётах домашний каталог заменён на `~`. Содержимое тестов, счётчики и результаты сохранены. Штатный верификатор запускался на исходных XML, затем на распакованных копиях. [Вывод по каждому файлу](tests/verifier.txt) содержит в том числе ожидаемые отказы на предыдущих неуспешных запусках из `tests/diagnostics`. В основном каталоге лежат последние результаты по каждому режиму.

```bash
set -eu
e=Docs/review/ART.REWORK.Foundations
reports=$(mktemp -d)
for f in "$e"/tests/*.xml.gz; do
  gzip -dc "$f" > "$reports/$(basename "$f" .gz)"
done
cmp "$e/round-1.sha256" "$e/round-2.sha256"
shasum -a 256 -c "$e/round-2.sha256"
git diff --check 52b9322 HEAD
python3 Scripts/verify_unity_test_results.py "$reports"
```
