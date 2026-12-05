# Арт-проход «Мост между островами» · #144

База `18812b2` (merge #147). [Спецификация и регрессии BRIDGE-07 и BRIDGE-08](../../BRIDGE_BETWEEN_ISLANDS.md#арт-проход-144).

## Источник полос и пятен

На обоих плато остались тени дороги и декора «Святилища», запечённые в `BattleIslandTop.png`. Когда builder сжимал и поворачивал копии меша плато, эти тени перемещались вместе с UV и оказывались на открытой траве. Полосы сохранились при отключении площадок, декора и активного оверлея. При замене только `_BaseMap` плато однотонной поверхностью полосы и пятна исчезли. Исходная текстура явно рисует дорожную тень по маршруту «Святилища» и контактные тени по позициям его ворот, Сердца и декора.

![Изоляция слоёв в исходном Play Mode](isolation.png)

Слева направо, сверху вниз.

| Ряд | Слева | Справа |
| --- | --- | --- |
| 1 | Штатная подготовка | Скрыты строительные площадки |
| 2 | Скрыты две сакуры и два фонаря | Выбрана площадка `(-4, -1)`, оверлей активен |
| 3 | Скрыты renderer-компоненты активного оверлея, панель строительства открыта | Временно заменена только текстура обоих плато через MaterialPropertyBlock |

## Кадры Unity Play Mode

Unity 6000.3.28f1 (8f082d2fe476), macOS arm64, Apple M4 Pro / Metal, штатная камера `Battle.unity`, профиль Mobile. Полные PNG получены из Game View в 1637×913. Крупные планы ворот вырезаны по одному прямоугольнику из полных кадров подготовки. Перед боем выбран Flame, без башен. Бой снят на 20-м фиксированном тике первой волны. Тень появляется в проёме, проходит порог и продолжает движение по светлой кладке.

Исходные кадры сняты на `18812b2` временной Play Mode фикстурой с теми же командами выбора стихии и теми же тиками. При изоляции каждый предыдущий слой восстанавливался перед следующим сравнением.

| Кадр | До | После |
| --- | --- | --- |
| Общий вид островов | [Подготовка](before-board.png) | [Подготовка](after-board.png) |
| Ворота и первый поворот | [Крупный план](before-gate.png) | [Крупный план](after-gate.png) |
| Выход Тени | [Волна 1, тик 20](before-combat.png) | [Волна 1, тик 20](after-combat.png) |

Крупные планы боя на тиках 1, 10, 20 и 36. Верхний ряд снят до правок, нижний — после.

![Выход первой Тени из проёма и движение по кладке](exit-sequence.png)

[Выход Тени, 36 последовательных кадров Play Mode](shade-exit.mp4) · [Контроль «Святилища» в той же Game View](sanctuary.png)

## VERIFIED

- Builder подключает отдельную текстуру травы для обоих островов и создаёт один меш дороги из 552 треугольников. Ширина 0,96 ед. и масштаб UV 0,48 повтора на единицу совпадают со «Святилищем». Прямые участки, четыре дуги и мост используют одну UV-развёртку и материал кладки. Положение ворот в проекции задаёт pivot проёма над началом маршрута. Точка спавна и порог используют прежние игровые координаты.
- Два последовательных запуска `VEILWARD → Rebuild Bridge Mission` дали одинаковые SHA-256 префаба, меша, материала и настроек импорта травы. Сцены `Battle` и `MainMenu` сверены с main. [Контрольные SHA-256](rebuild.sha256)
- Генерация травы из источника с Pillow 12.3.0 воспроизводит PNG побайтно. SHA-256 в манифесте совпали для 34 выходных PNG и 11 мастеров. Ссылки на меши, материалы и скрипты префаба проверены в Unity. `IosBuild.ValidateProject` проверил сохранённые сцены.
- Play Mode проверяет проекцию проёма с допуском 0,5 пикселя, наличие покрытия по всей оси маршрута, соответствие площадок сетке и позицию визуального объекта первой Тени. Два победных маршрута и Continue на обеих версиях миссии входят в полные suites.
- В контрольных кадрах «Святилища» до и после совпали пиксели дороги и острова. Разница ограничилась областью 22×4 пикселя на анимированном Сердце. Оба кадра сняты в подготовке после выбора Flame.
- Static **38/38**, EditMode **1429/1429**, графический PlayMode **161/161**, целевой сценарий съёмки **1/1**. В трёх отчётах Unity по 0 failed, skipped и inconclusive. Проверка проекта и `git diff --check` прошли.

Команды проверок запускались из корня проекта. Полные suites временно сериализуют служебные изменения сцен и материалов. Перед съёмкой финальных кадров и после завершения suites эти файлы сверены и восстановлены до байтов базовой ревизии.

```bash
unity_editor=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
results=/tmp/veilward-144
mkdir -p "$results"

for round in 1 2; do
  "$unity_editor" -batchmode -nographics -projectPath "$PWD" \
    -executeMethod Veilward.Editor.BattleSceneBuilder.RebuildBridgeMission -quit \
    -logFile "$results/rebuild-verified-$round.log"
done
shasum -c Docs/review/BRIDGE.ART/rebuild.sha256
"$unity_editor" -batchmode -nographics -projectPath "$PWD" \
  -executeMethod Veilward.Editor.IosBuild.ValidateProject -quit -logFile "$results/Validate-final.log"
"$unity_editor" -batchmode -nographics -projectPath "$PWD" -runTests -testPlatform EditMode \
  -testResults "$results/EditMode-final.xml" -logFile "$results/EditMode-final.log"
VEILWARD_BRIDGE_ART_CAPTURE_DIR="$results/after-final" "$unity_editor" -projectPath "$PWD" \
  -runTests -testPlatform PlayMode \
  -testFilter Veilward.Tests.PlayMode.BridgeMissionPlayModeTests.BridgeArt_MatchesRouteThroughTheGateAndAcrossBothLandings \
  -testResults "$results/ArtCapture-final.xml" -logFile "$results/ArtCapture-final.log" \
  -screen-width 1600 -screen-height 900
"$unity_editor" -projectPath "$PWD" -runTests -testPlatform PlayMode \
  -testResults "$results/PlayMode-final.xml" -logFile "$results/PlayMode-final.log" \
  -screen-width 1600 -screen-height 900
python3 Scripts/verify_unity_test_results.py "$results/EditMode-final.xml"
python3 Scripts/verify_unity_test_results.py "$results/ArtCapture-final.xml"
python3 Scripts/verify_unity_test_results.py "$results/PlayMode-final.xml"
./Scripts/run-static-checks.sh
git diff --check
```

## NOT VERIFIED / BLOCKED

Финальная приёмка на телефоне отложена до prerelease QA #53/#54/#55. Измерения кадрового времени и памяти на устройстве входят в тот же этап.
