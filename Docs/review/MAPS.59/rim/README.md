# Переход травы в мох · повторный проход PR #153

[Спецификация MAP59-05](specification.md). «До» снято на `70cfe2a` после предыдущего прохода. «После» снято с пересобранными текстурами. Unity 6000.3.28f1, macOS arm64 / Apple M4 Pro / Metal, профиль Mobile. Все полные PNG сняты в 1637×913 в подготовке с одной штатной камерой `Battle.unity`. Крупные планы вырезаны по одним координатам из полных PNG в исходном разрешении.

| Участок | Общий кадр | Крупный план | Изоляция |
| --- | --- | --- | --- |
| Святилище, между водопадами | [До](sanctuary-before.png) · [После](sanctuary-after.png) | [До](sanctuary-falls-before.png) · [После](sanctuary-falls-after.png) | [Три состояния](sanctuary-isolation.png) |
| Обсерватория, передний край | [До](observatory-before.png) · [После](observatory-after.png) | [До](observatory-front-before.png) · [После](observatory-front-after.png) | [Три состояния](observatory-isolation.png) |
| Мост, остров ворот | [До](bridge-before.png) · [После](bridge-after.png) | [До](bridge-gate-before.png) · [После](bridge-gate-after.png) | [Три состояния](bridge-isolation.png) |
| Мост, остров Сердца | [До](bridge-before.png) · [После](bridge-after.png) | [До](bridge-heart-before.png) · [После](bridge-heart-after.png) | |

## Что показала изоляция в Unity

В исходном Play Mode скрыли дорогу и декор. Через `MaterialPropertyBlock` подменяли одну `_BaseMap` за раз, с прежней фильтрацией и мипами. Первый контроль приводил край обеих травяных текстур к базовому цвету мха `(86, 126, 97)`, оставляя середину покрытия. Светлый контур оставался. Второй контроль приводил к тому же цвету первые 160 рядов текстуры скалы и возвращал оригинал плавным переходом до ряда 224. Непрерывная линия пропала. На самом UV-стыке использовался общий базовый тон. Остаточную линию давал светлый рисованный мазок на верхушках мха внутри верхней полосы атласа скалы. Зерно травы раньше угасало перед стыком, и на гладком фоне мазок выделялся сильнее.

Ретушь мягко сжимает яркость зелёных участков на верхушках, плавно возвращает авторские тона в глубине и переносит общее зерно кисти на оба покрытия и верхний участок скалы. Структура выступов и тёмные контуры мха читаются. Ряды скалы с 268-го до низа совпадают с `70cfe2a` попиксельно. [Происхождение](../../../../ArtSource/InkAndLanterns/Battlefield/PROVENANCE.md)

## VERIFIED

- Полные кадры и вырезки подтверждают цельный переход травы в мох на игровом масштабе. Сохранены игровые маршруты, сетка, геометрия скалы, камера, ссылки Unity и GUID.
- Три PNG воспроизводятся побайтно штатным экспортом `--terrain-only` с Pillow 12.3.0. Unity выполнила штатный импорт окружения, пересборку Моста и Обсерватории и проверку сохранённых сцен. [Контрольные суммы](rebuild.sha256)
- Static **38/38**, EditMode **1448/1448**, графический PlayMode **178/178**, целевой сценарий **1/1**. В трёх отчётах Unity 0 failed, skipped и inconclusive. Проверка метаданных Unity и `git diff --check` прошли.

## Воспроизведение

```bash
unity_editor=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
results=/tmp/veilward-map59-rim
mkdir -p "$results"

python3 ArtSource/InkAndLanterns/Battlefield/prepare_battlefield_art.py --terrain-only
for method in BattleEnvironmentBuilder.ImportBattlefieldArt BattleSceneBuilder.RebuildBridgeMission BattleSceneBuilder.RebuildObservatoryMission; do
  "$unity_editor" -batchmode -nographics -projectPath "$PWD" -executeMethod "Veilward.Editor.$method" \
    -quit -logFile "$results/$method.log"
done
shasum -a 256 -c Docs/review/MAPS.59/rim/rebuild.sha256
"$unity_editor" -batchmode -nographics -projectPath "$PWD" -executeMethod Veilward.Editor.IosBuild.ValidateProject \
  -quit -logFile "$results/Validate.log"
VEILWARD_MAP59_CAPTURE_DIR="$results/final" "$unity_editor" -projectPath "$PWD" -runTests \
  -testPlatform PlayMode -testFilter Veilward.Tests.PlayMode.MissionVisualPlayModeTests \
  -testResults "$results/Visual-final.xml" -logFile "$results/Visual-final.log" -screen-width 1600 -screen-height 900
"$unity_editor" -batchmode -nographics -projectPath "$PWD" -runTests -testPlatform EditMode \
  -testResults "$results/EditMode.xml" -logFile "$results/EditMode.log"
"$unity_editor" -projectPath "$PWD" -runTests -testPlatform PlayMode -testResults "$results/PlayMode.xml" \
  -logFile "$results/PlayMode.log" -screen-width 1600 -screen-height 900
python3 Scripts/verify_unity_test_results.py "$results/EditMode.xml"
python3 Scripts/verify_unity_test_results.py "$results/PlayMode.xml"
python3 Scripts/verify_unity_test_results.py "$results/Visual-final.xml"
./Scripts/run-static-checks.sh
git diff --check
```

Сопутствующую сериализацию материалов и сцен восстановили до байтов HEAD перед валидацией и после тестов.

## NOT VERIFIED / BLOCKED

Приёмка на физическом телефоне отложена до prerelease QA #53/#54/#55.
