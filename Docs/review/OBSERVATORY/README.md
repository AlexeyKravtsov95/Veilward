# Обсерватория · проверки

База `cec29bf`, merge #148. Unity 6000.3.28f1 (8f082d2fe476), macOS 27.0.1 arm64, Apple M4 Pro / Metal, штатная камера и игровой HUD. Кадры сняты из Game View в Play Mode, 1637×913.

## Карта и сравнение с Мостом

| Расстановка | Подготовка волны 1 | Волна 6, тик 228 | Итог |
| --- | --- | --- | --- |
| Терраса | [Flame на террасе](terrace-preparation.webp) | [Обычные Тени, броня и Страж](terrace-dense-wave.webp) | [Победа, 14 HP](terrace-victory.webp) |
| По периметру | [Gale на двух флангах](distributed-preparation.webp) | [Обычные Тени, броня и Страж](distributed-dense-wave.webp) | [Победа, 13 HP](distributed-victory.webp) |

[Схема покрытия](coverage.png) построена по оси маршрута и радиусу Flame I (3 ед.). Площадка `(-5, -1)` достаёт до ворот и держит первые 3,83 ед. дороги. Площадка террасы `(-1, 0)` вступает в бой позже и охватывает два непрерывных участка на расстояниях 2,76–7,24 и 13,17–19,24 от ворот.

[Стык при появлении Тени](gate-tick-01.png) · [выход на кладку, тик 20](gate-tick-20.png) · [стык на принятом Мосту #148](../BRIDGE.ART/after-gate.png). В Обсерватории и на Мосту дорога использует один материал кладки, ширину 0,96 ед. и масштаб UV 0,48 повтора на единицу. Новый меш сохраняет скос кромки под порогом. Тест сравнивает проекцию оси дороги с проёмом ворот с допуском 0,5 пикселя, проверяет всю ось шагом 0,05 ед. и сверяет площадки с игровой сеткой. Крупные планы вырезаны из полных кадров.

Плато использует существующие меши Святилища и траву Моста. Дорогу, террасу, стрелки и кольца обсерватории создал `BattleEnvironmentBuilder`. Сцена подключает новые префаб, меши и два материала. Принятые общие ассеты сверены по Git, а выходы сборщика Моста повторили SHA-256 из #148. Полные кадры сохранены в WebP без потерь.

## Баланс

| Волна | Обычная Тень | Бронированная Тень | Страж |
| --- | ---: | ---: | ---: |
| 1 | 5 × 1,02 ед./с | — | — |
| 2 | 7 × 1,16 ед./с | — | — |
| 3 | 9 × 1,30 ед./с | — | — |
| 4 | 8 × 1,55 ед./с | 3 | — |
| 5 | 12 × 1,82 ед./с | 4 | — |
| 6 | 14 × 1,95 ед./с | 5 | 1 |

Бронированная Тень имеет 140 HP, броню 8 и скорость 0,82 ед./с. Страж имеет 600 HP и броню 5. Стартовый бюджет 175 золотых, здоровье Сердца 14. Открытие второй стихии после третьей волны. За волну начисляется 52 золотых, за обычную или бронированную Тень 9, за Стража 50.

- **Терраса.** В первом раунде две Flame. К третьему заняты все четыре площадки террасы. Tide и Steam усиливают второй и третий проходы. Сердце сохранило 14 HP, 68 из 68 противников убиты. Печать применена на тике 551 финальной волны, бой окончен на тике 1019.
- **Периметр.** Gale открывает огонь у ворот и на восточном повороте. Stone прикрывает дальнюю петлю, восток и южную кромку. Сердце сохранило 13 HP, 67 из 68 противников убиты. Печать применена на тике 581, бой окончен на тике 963.

Первые прогоны с меньшими вложениями в шестую волну закончились поражением. Состав и параметры финальной волны сохранились. В обоих контрольных повторах шестой волны с финальной расстановкой без Печати Страж дошёл до Сердца. У него оставалось 101 HP в варианте террасы и 141 HP в варианте периметра. В победных вариантах средства пошли на вторую линию огня и пробитие брони. [Покомандный план и проверка](../../../Assets/_Game/Tests/PlayMode/ObservatoryMissionPlayModeTests.cs) · [Результаты по волнам и контроль без Печати](runs.txt).

## CAMP-01

[Закрытая карточка](locked-card.webp) · [победа на Мосту и Next Mission](bridge-next-mission.webp) · [доступ после перезапуска](unlocked-after-restart.webp).

Открытие получено в настоящем победном забеге Bridge v2. Второй процесс Unity использовал тот же каталог профиля, удалил боевой слот и открыл миссию через Bootstrap → Main Menu. Проверены поражение на Мосту, отказ закрытой карточки без потери слота и повтор записи доступа после искусственного сбоя. Continue в Обсерватории восстановил подготовку к волне 3 с башнями и исходным остатком здоровья и золота. Retry на обеих победах открыл чистую Обсерваторию. В полной проверке загружены исходные слоты Sanctuary v3 и Bridge v1/v2.

## VERIFIED

- Static **38/38**, версия Unity, пакеты, .meta, GUID и Assembly Definitions. `git diff --check` прошёл.
- EditMode **1432/1432**, графический PlayMode **167/167**, выделенный проход с записью открытия **6/6**, холодный перезапуск **1/1**. Failed, skipped и inconclusive — 0.
- Два последовательных запуска `RebuildObservatoryMission` дали одинаковые SHA-256 для сцен, префаба, мешей и материалов. Отдельная пересборка Моста сохранила эти хеши и совпала по своим ассетам с #148. `IosBuild.ValidateProject` проверил сохранённые сцены и ссылки. [Манифест](rebuild.sha256).

Команды из корня проекта. `results` указывает на изолированный каталог в `TestResults`. EditMode включает пересериализующие тесты сборщиков. Между прогонами возвращаются проверенные байты сцен, материалов, базовых префабов и настройки Mobile RP.

```bash
unity_editor=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
results="$PWD/TestResults/observatory"
mkdir -p "$results"
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
git diff --check

for round in 1 2; do
  "$unity_editor" -batchmode -nographics -projectPath "$PWD" \
    -executeMethod Veilward.Editor.BattleSceneBuilder.RebuildObservatoryMission -quit \
    -logFile "$results/rebuild-verified-$round.log"
  shasum -a 256 -c Docs/review/OBSERVATORY/rebuild.sha256
done
"$unity_editor" -batchmode -nographics -projectPath "$PWD" \
  -executeMethod Veilward.Editor.BattleSceneBuilder.RebuildBridgeMission -quit -logFile "$results/rebuild-bridge.log"
sed '/Assets\/_Game\/Scenes\//d' Docs/review/BRIDGE.ART/rebuild.sha256 > "$results/bridge-rebuild.sha256"
shasum -a 256 -c "$results/bridge-rebuild.sha256"
shasum -a 256 -c Docs/review/OBSERVATORY/rebuild.sha256
"$unity_editor" -batchmode -nographics -projectPath "$PWD" \
  -executeMethod Veilward.Editor.IosBuild.ValidateProject -quit -logFile "$results/Validate.log"
"$unity_editor" -batchmode -nographics -projectPath "$PWD" -runTests -testPlatform EditMode \
  -testResults "$results/EditMode.xml" -logFile "$results/EditMode.log"
VEILWARD_OBSERVATORY_CAPTURE_DIR="$results/frames-verified" "$unity_editor" -projectPath "$PWD" \
  -runTests -testPlatform PlayMode -testResults "$results/PlayMode.xml" \
  -logFile "$results/PlayMode.log" -screen-width 1600 -screen-height 900

export VEILWARD_OBSERVATORY_RESTART_ROOT="$(mktemp -d)"
export VEILWARD_OBSERVATORY_CAPTURE_DIR="$results/frames-verified"
"$unity_editor" -projectPath "$PWD" -runTests -testPlatform PlayMode \
  -testFilter 'ObservatoryMissionPlayModeTests|ObservatoryAccess_|ObservatoryUnlock_|GaleStart_WinsWithStoneOnBothIslands' -testResults "$results/BridgeVictory.xml" \
  -logFile "$results/BridgeVictory.log" -screen-width 1600 -screen-height 900
"$unity_editor" -projectPath "$PWD" -runTests -testPlatform PlayMode \
  -testFilter ObservatoryRestart_OpensCardAfterCheckpointDeletion -testResults "$results/Restart.xml" \
  -logFile "$results/Restart.log" -screen-width 1600 -screen-height 900
for report in EditMode PlayMode BridgeVictory Restart; do
  python3 Scripts/verify_unity_test_results.py "$results/$report.xml"
done
```

## NOT VERIFIED / BLOCKED

Финальное дизайн-ревью и измерения на физическом iPhone отложены до prerelease QA #53/#54/#55.

## Проверка правки после ревью

Победа из импортированного слота Bridge v1 теперь восстанавливает обе карточки. Результаты эксперимента на чистом профиле, проверки сбоев записи и повторного запуска приведены отдельно. [Доступ после победы из старого слота](legacy-replay.md)
