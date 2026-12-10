# Воспроизведение

Исходный SHA `f4057e041f5fb04feb6dac6ca81b34ee18056cf1`. Unity 6000.3.28f1. Процессы Unity запускались последовательно в одном checkout. Тестовые драйверы работали только в Editor и сохранены в `replay/`. Перед git diff восстановлены байты файлов, пересериализованных Unity. Полные локальные логи находятся в `TestResults/prerelease-318/`.

## Экспорт и EditMode

```bash
out="$PWD/TestResults/prerelease-318"
editor=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
mkdir -p "$out"
git fetch origin main
git rev-parse HEAD origin/main
./Scripts/export-android.py --version 0.1.0 --version-code 318
(cd Builds/Android/0.1.0-318 && shasum -a 256 veilward-0.1.0-vc318.apk)
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
git diff --check
caffeinate -dis "$editor" -batchmode -nographics -projectPath "$PWD" -buildTarget Android \
  --burst-disable-compilation -runTests -testPlatform EditMode \
  -testResults "$out/EditMode.xml" -logFile "$out/EditMode.log"
python3 Scripts/verify_unity_test_results.py "$out/EditMode.xml"
```

Если Gradle сообщает `No space left on device`, освободить место на томе checkout и восстановить только пересериализацию, перечисленную в собственном `last-tracked-drift.json`. После остановки Unity проверить и убрать созданные неудачной попыткой `Assets/Resources/PerformanceTestRunInfo.json` и `PerformanceTestRunSettings.json` с соответствующими `.meta`. Экспортёр требует чистых `Assets`, `Packages` и `ProjectSettings`.

## PlayMode кампании, #178 и перезапуски

Для повторения сквозного теста подготовить чистые файлы в тестовой ветке. Объявление `BridgeMissionPlayModeTests` временно сделать `sealed partial` и скопировать `replay/CampaignThrough.EditorTest.cs.txt` в `Assets/_Game/Tests/PlayMode/PrereleaseCampaignEvidence.cs`. Во время экспорта APK этот драйвер отсутствовал. Сохранить исходные байты объявления перед заменой. Восстановить его и убрать временный файл с созданным `.meta` после тестов.

```bash
run_play() {
  local name="$1" restart="$2" frames="$3"
  shift 3
  caffeinate -dis open -W -a "/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app" \
    --env "VEILWARD_PRERELEASE_EVIDENCE=$out" \
    --env "VEILWARD_LAST_SEAL_RESTART_ROOT=$restart" \
    --env "VEILWARD_LAST_SEAL_CAPTURE_DIR=$frames" \
    --args -projectPath "$PWD" -buildTarget Android --burst-disable-compilation -runTests \
    -testPlatform PlayMode -testResults "$out/$name.xml" -logFile "$out/$name.log" \
    -screen-width 1600 -screen-height 900 "$@"
  python3 Scripts/verify_unity_test_results.py "$out/$name.xml"
}

run_play PlayMode "" "$out/final-save-frames"
profile="$(mktemp -d "$out/final-restart.XXXXXX")"
run_play Final-1-Write "$profile" "" -testFilter LastSealMissionPlayModeTests.Restart_WritePreparationBeforeFinal
run_play Final-2-Continue "$profile" "" -testFilter LastSealMissionPlayModeTests.Restart_ContinuesExactPreparationAndFinishes
run_play Final-3-NoSlot "$profile" "" -testFilter LastSealMissionPlayModeTests.Restart_CompletedRecordWithoutCombatSlot
```

`SteamDeployment_WinsAndDefeatedRetryKeepsCampaignComplete`, `TransientRecordFailure_RetrySavesVictoryAndStaysOnResult` и `PersistentRecordFailure_LeaveUnsavedKeepsCheckpointAndContinue` выполняются в полном наборе. В изолированном Android-профиле для физического повтора подготовить `LastSeal` W6, создать каталог `campaign-stars-v1-last-seal-v1` на месте файла рекорда и победить. Для временного отказа убрать пустой каталог перед «Повторить запись». Для постоянного оставить каталог, снова нажать «Повторить запись», затем «На карту без записи», сверить хеши `wave-checkpoint-v1.json` и `wave-checkpoint-v1.json.bak` и восстановиться через Continue.

Для проверки расстановок скопировать `replay/PlacementSensitivity.EditorTest.cs.txt` в `Assets/_Game/Tests/PlayMode/PrereleasePlacementEvidence.cs` c тем же временным объявлением `partial`. Первый парный запуск использовал расстояние ровно один шаг в условии `substitutions`, экспорт `VEILWARD_OBSERVATORY_CAPTURE_DIR="$out/observatory-frames"` в GUI Unity через `--env` и фильтр ниже. Во втором запуске использованы два шага и каждый тест запущен самостоятельно, при выключенном захвате Обсерватории.

```bash
# Первый парный запуск с дополнительным --env VEILWARD_OBSERVATORY_CAPTURE_DIR в open
run_play Placement-and-Terrace-first "" "" -testFilter \
  'Prerelease_NeighboringPlacementSensitivity;ObservatoryMissionPlayModeTests.Terrace_WinsAndContinuesFromPreparation'

run_play Placement "" "" -testFilter Prerelease_NeighboringPlacementSensitivity
run_play Terrace-Isolated "" "" -testFilter ObservatoryMissionPlayModeTests.Terrace_WinsAndContinuesFromPreparation
```

## APK и физические устройства

Обновление на TECNO проведено командой `adb install -r` с APK 317 на 318. Пакеты имели совпадающую подпись. Перед созданием контрольного профиля проверено отсутствие файлов в корне боевого слота. Записи получены из предыдущего тестового профиля `TestResults/observatory-campaign-swarm/profile`, контроль W8 из `Docs/review/VFX.1c/reports/earned-preparation8.json`. В корне пакета проверены контрольные суммы существующих файлов до установки, после установки и после перезапуска. Каталог прежнего эксперимента оставался на месте.

```bash
PKG=com.veilward.spiritdefense
adb install -r Builds/Android/0.1.0-318/veilward-0.1.0-vc318.apk
adb shell am start -n "$PKG/com.unity3d.player.UnityPlayerGameActivity"
adb shell dumpsys input | rg 'Viewport INTERNAL:.*orientation='
adb shell dumpsys window displays | rg 'mCurrentAppOrientation|mUserRotationMode|mSensorRotation'
adb exec-out screencap -p > screen.png
# Для cold Continue после Home → Resume остановить приложение посреди волны.
adb shell am force-stop "$PKG"
adb shell am start -n "$PKG/com.unity3d.player.UnityPlayerGameActivity"
```

В Android с жестовой навигацией Back отправлялся горизонтальным свайпом от системного края. Для проверки звука использованы строки Output/Mixer из `adb shell dumpsys media.audio_flinger`, отфильтрованные по PID Veilward. Запись вывода AudioFlinger подтверждает состояние дорожки и продвижение PCM-счётчика.
