# Provenance — ART.REWORK.2b Battlefield Art (Hybrid A + Calm Background B)

Оформлено по контракту `Docs/ART_PIPELINE.md`.

## Исходные мастера (`ArtSource/InkAndLanterns/Battlefield/Masters/`)

Сгенерированы 02.12.2026 встроенным инструментом генерации изображений (`image-generator` / `generate_image`) в соответствии с утверждённым стилем «Чернила и фонари» (`ArtSource/References/ART_REWORK_0/ink-and-lanterns-concept.png`) и утверждённым гибридом `ART.REWORK.2a` (`concept_a_environment_master.jpg`, `concept_b_environment_master.jpg`, `heart_of_the_seal_master.jpg`). Модель, версия и seed инструментом не раскрыты; правовое и коммерческое одобрение остаётся за владельцем проекта.

- `SealHeartNormalSheet.jpg`: 3 изолированных слоя на `#FFFFFF` (компактный восьмигранный подиум, парящий кристалл, наклонное руническое кольцо).
- `SealHeartDamagedSheet.jpg`: 2 изолированных слоя leak-импульса на `#FFFFFF` (кораллово-алый треснутый кристалл и расколотое руническое кольцо).
- `SpawnToriiAndDecorSheet.jpg`: 3 изолированных слоя на `#FFFFFF` (ворота-тории Spawn, ветвь сакуры и каменный фонарь для неигровых внешних углов).
- `IslandCliffSide.jpg`: рисованная слоистая скальная стена с мшистой кромкой и тушевыми контурами.
- `RoadFlagstone.jpg`: рисованные плиты выветренного тёплого песчаника с тёмно-сланцевыми бордюрами.

## Детерминированная подготовка runtime-ассетов

Скрипт `ArtSource/InkAndLanterns/Battlefield/prepare_battlefield_art.py` (Python 3 + Pillow):
- Извлекает 8 RGBA-спрайтов из мастеров с flood-fill удалением белого фона, открытием внутренних просветов (арка торий, центр рунических колец) и деконтаминацией кромок.
- Создаёт бесшовные по горизонтали `BattleIslandCliff.png` и `BattleRoadFlagstone.png`.
- Детерминированно синтезирует спокойный 3-слойный низкоконтрастный фон Концепта B (`BattleBackdropSky.png`, `BattleBackdropClouds.png`, `BattleBackdropMist.png`, без луны и пагод), спокойную матовую нефритово-мшистую площадку (`BattleIslandTop.png`), водопадную ленту (`BattleWaterfall.png`) и вспомогательные VFX-спрайты Сердца (`SealHeartGlow.png`, `SealHeartShock.png`, `SealHeartWisps.png`).
- Все SHA-256 хэши мастеров и выходных PNG зафиксированы в `ArtSource/InkAndLanterns/Battlefield/battlefield_hashes.json`.
