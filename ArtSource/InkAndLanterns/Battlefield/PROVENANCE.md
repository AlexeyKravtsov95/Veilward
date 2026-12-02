# Provenance — ART.REWORK.2b Battlefield Art (Hybrid A + Calm Background B)

Оформлено по контракту `Docs/ART_PIPELINE.md`.

## Исходные мастера (`ArtSource/InkAndLanterns/Battlefield/Masters/`)

Сгенерированы 02.12.2026 встроенным инструментом генерации изображений (`image-generator` / `generate_image`) в соответствии с утверждённым стилем «Чернила и фонари» (`ArtSource/References/ART_REWORK_0/ink-and-lanterns-concept.png`) и утверждённым гибридом `ART.REWORK.2a` (`concept_a_environment_master.jpg`, `concept_b_environment_master.jpg`, `heart_of_the_seal_master.jpg`). Модель, версия и seed инструментом не раскрыты; правовое и коммерческое одобрение остаётся за владельцем проекта.

- `SealHeartNormalSheet.jpg`: 3 изолированных слоя на `#FFFFFF` (компактный восьмигранный подиум, парящий кристалл, наклонное руническое кольцо; из него извлекаются кристалл и восточное руническое кольцо с усиленным тушевым контрастом).
- `SealHeartV2NormalSheet.jpg`: уточнённый мастер Сердца Печати на `#FFFFFF` — из него извлекается выразительный ступенчатый тёмно-сланцевый восьмигранный подиум с бронзовым кантом, фронтально-левой лестницей из песчаника к дороге `(4,2)` и светящимся бирюзовым колодцем печати.
- `SealHeartDamagedSheet.jpg`: 2 изолированных слоя leak-импульса на `#FFFFFF` (кораллово-алый треснутый кристалл и расколотое руническое кольцо).
- `SpawnToriiAndDecorSheet.jpg`: 3 изолированных слоя на `#FFFFFF` (ворота-тории Spawn, разделённые на `SpawnToriiBack`/`SpawnToriiFront` с точным pivot `(0.469, 0.117)` для выравнивания прохода по оси дороги, ветвь сакуры и каменный фонарь).
- `PeripheralRocksAndFoliageSheet.jpg`: 4 изолированных слоя на `#FFFFFF` (группа мшистых камней с папоротником `PropMossRocksA.png`, скальный бонсай-куст `PropBonsaiShrub.png`, куст папоротника `PropFernTuft.png` и прибрежные влажные валуны `PropRiverBoulders.png` для внешнего периметра и флангов чаш водопадов).
- `IslandCliffSide.jpg`: рисованная террасная скальная стена с мшистой кромкой, уступами и тушевыми контурами.
- `RoadFlagstone.jpg`: рисованные плиты выветренного тёплого песчаника с тёмно-сланцевыми бордюрами (подготовлены в RGBA с органичной мшистой кромкой для вписывания в грунт).
- `ArtSource/References/ART_REWORK_2/concept_a_environment_master.jpg`: утверждённый мастер Концепта A (из него извлечены левый и правый каменные истоки-чаши водопадов `WaterfallBasinLeft.png` и `WaterfallBasinRight.png`).

## Детерминированная подготовка runtime-ассетов

Скрипт `ArtSource/InkAndLanterns/Battlefield/prepare_battlefield_art.py` (Python 3 + Pillow):
- Извлекает и очищает RGBA-спрайты Сердца Печати, ворот-торий (`SpawnToriiGate`, `SpawnToriiBack`, `SpawnToriiFront`), декора и каменных чаш водопадов (`WaterfallBasinLeft`, `WaterfallBasinRight`).
- Создаёт бесшовные по горизонтали `BattleIslandCliff.png` и `BattleRoadFlagstone.png` (RGBA с мшистыми краями).
- Детерминированно синтезирует спокойный 3-слойный низкоконтрастный фон Концепта B (`BattleBackdropSky.png` с мягкими дальними горами, `BattleBackdropClouds.png` со средним слоем облаков, `BattleBackdropMist.png` с нижней дымкой за утёсом) + нижнюю облачную юбку `BattleCloudSkirt.png` под водопады, рисованную площадку с крупными мягкими пятнами тона и тушевым краем (`BattleIslandTop.png`) и вспомогательные VFX-спрайты Сердца (`SealHeartGlow.png`, `SealHeartShock.png`, `SealHeartWisps.png`).
- Все SHA-256 хэши мастеров и 23 выходных PNG зафиксированы в `ArtSource/InkAndLanterns/Battlefield/battlefield_hashes.json`.
