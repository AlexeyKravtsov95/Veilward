# Provenance — ART.REWORK.2b Battlefield Art (Hybrid A + Calm Background B)

Оформлено по контракту `Docs/ART_PIPELINE.md`.

## Исходные мастера (`ArtSource/InkAndLanterns/Battlefield/Masters/`)

Сгенерированы 02.12.2026 встроенным инструментом генерации изображений (`image-generator` / `generate_image`) в соответствии с утверждённым стилем «Чернила и фонари» (`ArtSource/References/ART_REWORK_0/ink-and-lanterns-concept.png`) и утверждённым гибридом `ART.REWORK.2a` (`concept_a_environment_master.jpg`, `concept_b_environment_master.jpg`, `heart_of_the_seal_master.jpg`). Модель, версия и seed инструментом не раскрыты; правовое и коммерческое одобрение остаётся за владельцем проекта.

- `SealHeartV3Sheet.jpg`: 3 изолированных слоя на `#FFFFFF` (монументальный 3-ярусный тёмно-сланцевый и бронзовый восьмигранный подиум со светящимся бирюзовым колодцем печати `SealHeartDais.png`, высокий гранёный янтарно-нефритовый кристалл `SealHeartCrystal.png` и наклонное золотое руническое кольцо, разделённое на заднюю дугу `SealHeartRing.png` и переднюю дугу `SealHeartRingFront.png` для обхвата талии кристалла).
- `SealHeartNormalSheet.jpg` / `SealHeartV2NormalSheet.jpg`: предыдущие рабочие мастера Сердца Печати (сохранены для воспроизводимости истории в `Masters/`).
- `SealHeartDamagedSheet.jpg`: 2 изолированных слоя leak-импульса на `#FFFFFF` (кораллово-алый треснутый кристалл и расколотое руническое кольцо).
- `SpawnToriiAndDecorSheet.jpg`: 3 изолированных слоя на `#FFFFFF` (ворота-тории Spawn, перспективно выровненные и разделённые на `SpawnToriiBack`/`SpawnToriiFront` с точным pivot `(0.4933, 0.1533)` для посадки обеих стоек на общие сланцевые пьедесталы порога, ветвь сакуры и каменный фонарь).
- `ToriiThresholdApproach.jpg`: изолированный вид сверху на `#FFFFFF` — резной тёмно-сланцевый каменный порог с двумя пьедесталами под стойки торий, скруглёнными бордюрами выхода на дорогу и коротким подходом из выветренных плит с мхом (`BattleSpawnThreshold.png`).
- `AsymmetricTerracedCliff.jpg`: неповторяющаяся панорамная асимметричная террасная скала (`BattleIslandCliff.png`, `2048×1024`, `Clamp`) с мощным лево-центральным бастионом, утопленной слоистой центральной стеной, правым скальным уступом, нависающим мхом и контрастной нижней кромкой скалы (без размытой светлой дымки внизу).
- `BroadFlagstoneRoad.jpg`: источник аутентичной кистевой фактуры тёплого песчаника и однорядного тёмно-сланцевого бордюра; из него детерминированно собирается светлая каменная кладка со швами вразбежку без сплошного центрального шва (`BattleRoadFlagstone.png`), плоский каменный подход старого моста (`BattleBridgeCauseway.png`) и 4-ступенчатые горизонтальные ступени святилища (`BattleSanctuaryStairs.png`).
- `PeripheralRocksAndFoliageSheet.jpg`: 4 изолированных слоя на `#FFFFFF` (группа мшистых камней с папоротником `PropMossRocksA.png`, скальный бонсай-куст `PropBonsaiShrub.png`, куст папоротника `PropFernTuft.png` и прибрежные влажные валуны `PropRiverBoulders.png` для внешнего периметра и флангов чаш водопадов).
- `IslandCliffSide.jpg` / `RoadFlagstone.jpg`: предыдущие рабочие мастера утёса и дороги (сохранены в `Masters/`).
- `ArtSource/References/ART_REWORK_2/concept_a_environment_master.jpg`: утверждённый мастер Концепта A (из него извлечены левый и правый каменные истоки-чаши водопадов `WaterfallBasinLeft.png` и `WaterfallBasinRight.png`, а также мягкая акварельная фактура луга для `BattleIslandTop.png`).

## Детерминированная подготовка runtime-ассетов

Скрипт `ArtSource/InkAndLanterns/Battlefield/prepare_battlefield_art.py` (Python 3 + Pillow):
- Извлекает и очищает RGBA-спрайты Сердца Печати (`SealHeartDais`, `SealHeartCrystal`, `SealHeartRing`, `SealHeartRingFront`, damaged-слои), ворот-торий (`SpawnToriiGate`, `SpawnToriiBack`, `SpawnToriiFront`), каменного порога с подходом (`BattleSpawnThreshold`), горизонтальных ступеней святилища (`BattleSanctuaryStairs`), декора и каменных чаш водопадов (`WaterfallBasinLeft`, `WaterfallBasinRight`).
- Готовит неповторяющийся панорамный асимметричный утёс `BattleIslandCliff.png` (`2048×1024`), бесшовную дорогу `BattleRoadFlagstone.png` и крупноформенную рисованную площадку `BattleIslandTop.png` (`2048×2048`) с мягкими обочинами и спокойным читаемым центром.
- Детерминированно собирает объёмные остатки разрушенного каменного моста за западным краем острова (`PropBridgeAbutment.png`, `PropBridgeRuins.png`) из реальных рисованных элементов `AsymmetricTerracedCliff.jpg`, `SpawnToriiAndDecorSheet.jpg` и `PeripheralRocksAndFoliageSheet.jpg`.
- Детерминированно синтезирует спокойный 3-слойный низкоконтрастный фон Концепта B (`BattleBackdropSky.png`, `BattleBackdropClouds.png`, `BattleBackdropMist.png`), затемнённую сумеречную дымку `BattleCloudSkirt.png` за утёсом, вспомогательные VFX-спрайты Сердца (`SealHeartGlow.png`, `SealHeartShock.png`, `SealHeartWisps.png`) и 3 слоя портала Разлома в проёме торий (`SpawnPortalVeil.png` с силуэтом разрушенной арки в глубине завесы, `SpawnPortalFlare.png`, `SpawnPortalSilhouette.png` на базе существующего спрайта `ShadeStride0.png`).
- Все SHA-256 хэши мастеров и 36 выходных PNG зафиксированы в `ArtSource/InkAndLanterns/Battlefield/battlefield_hashes.json`.
