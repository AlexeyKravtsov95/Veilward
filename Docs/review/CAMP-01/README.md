# CAMP-01 · Проверки

Unity 6000.3.28f1 (8f082d2fe476), macOS arm64, Apple M4 Pro, Metal. Кадры 1637×913 сняты из Game View в Play Mode. Тест проходит бой «Святилища» с сохранённой стратегией из BALANCE.1 через команды боевого контроллера и фиксированные тики. Кнопки переключают настоящие сцены MainMenu и Battle.

## Кадры

1. «Мост» закрыт в чистом профиле. [Кадр](bridge-locked.png)
2. Победа в «Святилище» и действие «Следующая миссия». [Кадр](sanctuary-next-mission.png)
3. «Мост» после перехода и выбора Gale. Первая волна, 12 HP, 170 золотых. [Кадр](bridge-after-victory.png)
4. После запуска второго процесса Unity обе миссии открыты. Чекпойнт забега удалён, Continue недоступен. [Кадр](bridge-unlocked.png)

## Исторические сохранения

| Файл | Проверка в Play Mode |
| --- | --- |
| [Sanctuary v3 до #143](../BRIDGE/sanctuary-v3-baseline.json) | Волна 2, 18 HP, 45 золотых, две башни, маршрут «Святилища». |
| [Bridge v1 из #143](../BRIDGE/heart-wave-6-preparation.json) | Волна 6, 7 HP, 85 золотых, шесть башен. В расписании волн 4–5 только обычные Тени. Retry загружает Bridge v2. |
| [Bridge v2 из #145](bridge-v2-wave-5.json) | Волна 5, 10 HP, 184 золотых, пять башен. В расписании пятой волны три бронированные Тени. Retry загружает свежий Bridge v2. |

Continue доступен для всех трёх файлов при закрытой карточке «Моста». Чтение сохраняет байты исходных файлов. Сценарий с повреждённым primary восстанавливает backup другой миссии. Файл #145 получен из штатного чекпойнта на merge-коммите `89e4278` перед покупками пятой волны в `GaleStart_WinsWithStoneOnBothIslands`. Во время прогона копировался файл из временного слота. SHA-256 `3dce6cae07458ac7658acd264bd3155c779ed9931ea01f05ef9aac33d9afc690`.

## VERIFIED

- Static **38/38**, проверка конфигурации Unity, пакетов, .meta, GUID и git diff прошли.
- EditMode **1428/1428**, включая REG214, независимость файлов и safe area в четырёх профилях. PlayMode **160/160**, включая победу, поражение, повторное прохождение, сбои записи и очистки слота, исторические файлы. Failed, skipped и inconclusive — 0.
- Графический сценарий победы и отдельный запуск с тем же профилем прошли **1/1 + 1/1**. Выбор из открытой карточки после Bootstrap запустил Bridge v2.

Команды из корня проекта. Полный EditMode включает тесты сборщика сцен. Их побочная пересериализация была снята перед итоговым графическим PlayMode, который проверял сцены из PR. Для проверки перезапуска первый процесс сохраняет открытие в изолированном профиле и завершает работу. Второй открывает тот же профиль, удаляет чекпойнт и проходит Bootstrap → Main Menu → Bridge.

```bash
unity_editor=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
results=$(mktemp -d)
export PYTHONDONTWRITEBYTECODE=1
./Scripts/run-static-checks.sh
git diff --check origin/main

# Сохраняем исходные файлы, которые Unity переписывала в ходе проверок.
tar -cf "$results/editor-inputs.tar" \
  Assets/Settings/Mobile_RPAsset.asset \
  Assets/_Game/Scenes/{Battle,MainMenu}.unity \
  Assets/_Game/Art/Materials/{AttackBeam,GrayboxShade,GrayboxTower,GrayboxTowerPreview,HealthBackground,HealthFill,RangePreview,ReactionEffect}.mat \
  Assets/_Game/Prefabs/{Shade,TestTower}.prefab
"$unity_editor" -batchmode -nographics -projectPath "$PWD" -runTests -testPlatform EditMode \
  -testResults "$results/EditMode.xml" -logFile "$results/EditMode.log"
tar -xf "$results/editor-inputs.tar"
"$unity_editor" -projectPath "$PWD" -runTests -testPlatform PlayMode \
  -testResults "$results/PlayMode-final.xml" -logFile "$results/PlayMode-final.log" -screen-width 1600 -screen-height 900
tar -xf "$results/editor-inputs.tar"

export VEILWARD_CAMP_RESTART_ROOT="$results/profile"
export VEILWARD_CAMP_CAPTURE_DIR="$results/frames"
"$unity_editor" -projectPath "$PWD" -runTests -testPlatform PlayMode \
  -testFilter CampaignVictory_OpensBridgeAndNextMission_AndCanReplay \
  -testResults "$results/Capture-final.xml" -logFile "$results/Capture-final.log" -screen-width 1600 -screen-height 900
"$unity_editor" -projectPath "$PWD" -runTests -testPlatform PlayMode \
  -testFilter CampaignRestart_OpensBothMissionsAfterCheckpointDeletion \
  -testResults "$results/Restart.xml" -logFile "$results/Restart.log" -screen-width 1600 -screen-height 900
tar -xf "$results/editor-inputs.tar"

for suite in EditMode PlayMode-final Capture-final Restart; do
  python3 Scripts/verify_unity_test_results.py "$results/$suite.xml"
done
```

## NOT VERIFIED / BLOCKED

Физический запуск на iPhone и Android и замеры производительности на устройствах. Проверка перезапуска выполнена в двух процессах Editor с тем же каталогом файлового профиля.
