# Повторная игра после победы из старого слота «Моста»

Правка по ревью #149. Unity 6000.3.28f1, macOS arm64, Metal. Оба кадра из Game View в Play Mode, 1637×913.

## VERIFIED

- Чистый профиль с оригинальным слотом Bridge v1 из #143 показывает две закрытые карточки и активную Continue. После Victory на шестой волне меню разрешает запустить новый «Мост» по правилам Bridge v2 и открыть «Обсерваторию». До правки усиленный тест падал на проверке сохранённой отметки «Моста» после Victory. [Кадр перед Continue](legacy-bridge-before-victory.webp)
- Во втором процессе Unity загружен тот же каталог профиля. Тест удалил боевой слот, прошёл Bootstrap → Main Menu, проверил обе карточки и запустил через них обе карты. Новый кадр после перезапуска попиксельно совпал с ранее сохранённым. [Обе карточки доступны](unlocked-after-restart.webp)
- Первая ошибка записи оставляет обе миссии закрытыми и сохраняет боевой слот. Если открыть «Мост» удалось, а запись «Обсерватории» временно недоступна, отметка «Моста» и безопасная точка остаются в профиле. Устранение сбоя позволяет завершить переход через Next Mission. Поражение из старого слота Bridge v2 сохраняет обе карточки закрытыми.
- Целевые Play Mode прогоны **2/2** и **1/1**. Static **38/38**, EditMode **1432/1432**, графический PlayMode **167/167**. Failed, skipped и inconclusive — 0 в итоговых запусках. `git diff --check` и контрольные SHA-256 исходных ассетов прошли.

Первый полный EditMode остановился из-за нехватки места при записи трассы REG214. После освобождения места повторный полный прогон прошёл.

Команды из корня проекта. Целевые запуски используют один временный каталог профиля. Полные проверки запущены без переопределения профиля, со штатной изоляцией тестов. Артефакты пересериализации Unity между прогонами возвращены к исходным байтам.

```bash
unity_editor=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
results="$PWD/TestResults/observatory-legacy-replay"
mkdir -p "$results"
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
git diff --check
shasum -a 256 -c Docs/review/OBSERVATORY/rebuild.sha256

(
  export VEILWARD_OBSERVATORY_RESTART_ROOT="$(mktemp -d "$results/profile.XXXXXXXX")"
  export VEILWARD_OBSERVATORY_CAPTURE_DIR="$results/frames"
  "$unity_editor" -projectPath "$PWD" -runTests -testPlatform PlayMode \
    -testFilter 'BridgeV1Continue_PreservesRules_AndNewGameStartsV2|ObservatoryUnlock_WriteFailurePreservesBridgeCheckpoint' \
    -testResults "$results/Import.xml" -logFile "$results/Import.log" -screen-width 1600 -screen-height 900
  "$unity_editor" -projectPath "$PWD" -runTests -testPlatform PlayMode \
    -testFilter ObservatoryRestart_OpensCardAfterCheckpointDeletion -testResults "$results/Restart.xml" \
    -logFile "$results/Restart.log" -screen-width 1600 -screen-height 900
)
"$unity_editor" -batchmode -nographics -projectPath "$PWD" -runTests -testPlatform EditMode \
  -testResults "$results/EditMode.xml" -logFile "$results/EditMode.log"
"$unity_editor" -projectPath "$PWD" -runTests -testPlatform PlayMode -testResults "$results/PlayMode.xml" \
  -logFile "$results/PlayMode.log" -screen-width 1600 -screen-height 900
for report in Import Restart EditMode PlayMode; do
  python3 Scripts/verify_unity_test_results.py "$results/$report.xml"
done
```

## NOT VERIFIED / BLOCKED

Финальное дизайн-ревью и измерения на физическом iPhone — prerelease QA #53/#54/#55. Кольца обсерватории и настил террасы остаются прототипами по итогам визуального ревью #149.
