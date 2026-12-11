# Алтарь Сердца — «Мост между островами»

Ветка `feat/bridge-heart-altar` от свежего `main` после #182 (`43af9cf`). Референс — второй узел одноэкранной [карты кампании](../CAMP-MAP-SINGLE-SCREEN/frames/20x9-ru-progress.webp) и исходный кадр боя миссии «Мост между островами». [Спецификация и регрессия](../../BRIDGE_HEART_ALTAR.md) · [Происхождение, импорт и пересборка арта](../../../ArtSource/BridgeHeartAltar/README.md) · [Карта кампании](../../../ArtSource/UI/InkAndLanterns/README.md)

## Эскиз поверх штатного кадра боя

Сначала выполнен эскиз поверх свежего штатного кадра боя Моста до внесения изменений в префаб. На нём проверены компактная посадка на дальнем острове `(5, 2)`, низкий открытый силуэт каменного алтаря с деревянными перилами и двумя тёплыми янтарными фонарями в стиле переправы, сведение ступеней с последними плитами дороги и запас высоты до кнопки `Начать волну`. [Эскиз](frames/paintover.webp) · [Задания генерации](PROMPTS.md)

## Два основных кадра Unity Play Mode

| Карта кампании · выбран узел 2 | Общая сцена боя · враги у Сердца |
| --- | --- |
| [![Узел 2 «Мост между островами»](frames/campaign.webp)](frames/campaign.webp) | [![Враги идут через мост и подходят к алтарю Сердца](frames/battle.webp)](frames/battle.webp) |

Со штатной камеры одновременно читаются переправа, подход по дальнему острову, низкий каменный алтарь с деревянными стойками и янтарными фонарями и живой бирюзовый кристалл `SealHeartView` в круглом каменном гнезде. На миниатюре узла 2 на карте кампании у дальнего правого конца моста добавлен небольшой бирюзовый акцент с миниатюрным каменным постаментом, сохраняющий ведущую роль арочного моста и тёплых фонарей.

## Сравнение стыка дороги до и после в одном ракурсе

![Сравнение стыка дороги до и после в одном ракурсе](frames/road-join-comparison.webp)

| Проверка | До | После |
| --- | --- | --- |
| Стык дороги и основания (крупно, один ракурс) | [До](frames/before-road-join.webp) | [После](frames/road-join.webp) · [С врагами у ступеней](frames/battle-road-join.webp) |
| Подготовка волны (общий кадр) | [До](frames/before-preparation.webp) | [После](frames/preparation.webp) |
| Бой с врагами у Сердца (общий кадр) | [До](frames/before-battle.webp) | [После](frames/battle.webp) |
| Карта кампании · узел 2 | [До](frames/before-campaign.webp) | [После](frames/campaign.webp) |

Основные кадры сняты в 1637×913 (RU), Unity 6000.3.28f1, macOS arm64 / Metal, активная платформа iOS. Крупные планы стыка вырезаны в одном прямоугольнике `400×300` вокруг `(4.5, 0.72, 2.0)` без перестановки камеры. Дополнительно: [профиль 20:9 · карта](frames/20x9-campaign.webp) · [профиль 20:9 · подготовка](frames/20x9-preparation.webp) · [профиль 16:10 · подготовка](frames/16x10-preparation.webp) · [импульс Сердца при потере ОЗ](frames/leak.webp) · [ролик подхода и прорыва](frames/approach.mp4) · [соседние башни `(5,1)` и `(6,2)`](frames/neighbor-towers.webp) · [Continue из существующего сейва Моста](frames/continue-save.webp) · [контроль Святилища](frames/sanctuary-control.webp) · [контроль Обсерватории](frames/observatory-control.webp)

## VERIFIED

### Проверки арт-пайплайна

- **Источник и воспроизводимость:** мастер `ArtSource/BridgeHeartAltar/BridgeHeartAltar_Master.jpg` (`1024×1024`) преобразуется детерминированным скриптом `ArtSource/BridgeHeartAltar/prepare_bridge_altar.py` в прозрачный `Assets/_Game/Art/Sprites/Battlefield/BridgeHeartAltar.png` (`1024×1024` RGBA, дефринжинг контура и просветов между верхними/правыми деревянными перилами, pivot в центре каменного гнезда `(0.5667, 0.4866)`). Карта кампании пересобирается скриптом `ArtSource/UI/InkAndLanterns/render_campaign_map.py` с сохранением пути, `.meta` и GUID `CampaignIslands.jpg`.
- **Импорт и материалы Unity:** проверены `alphaIsTransparency = true`, `mipMapsPreserveCoverage = true`, `maxTextureSize = 1024` и `ASTC 6×6` для `iPhone` и `Android`. Алтарь и контактная тень используют существующий материал `MAT_Battle_WaterfallBasin` (`Veilward/InkBattleSprite`, `_DepthWrite = 0`, `_StencilWriteMask = 0`, `sortingOrder` тени `-2` < алтаря `0`), благодаря чему враги свободно поднимаются по ступеням без синего stencil-силуэта, а башни на соседних клетках `(5, 1)` и `(6, 2)` сортируются корректно. Новых материалов, шейдеров, Render Features и пакетов не добавлено.
- **Ссылки и повторная сборка:** `VEILWARD → Rebuild Bridge Mission` (два последовательных прогона) дала побайтно совпадающие SHA-256 для `P_Environment_BridgeBetweenIslands.prefab`, `BridgeHeartAltar.png`, `BridgeHeartAltar.png.meta` и `BridgeRoute.asset`; `IosBuild.ValidateProject` прошла без ошибок. [Лог roundtrip и валидации](reports/Roundtrip.txt)
- **Изоляция:** `P_Environment_SealHeart_Ink.prefab`, `Battle.unity` (Святилище) и `P_Environment_Observatory.prefab` не изменены; визуально и тестами подтверждено, что алтарь применяется только в Мосте.

### Игровые и регрессионные проверки

- Сохранены маршрут `(-5,-2) → (-3,-2) → (-3,0) → (3,0) → (3,2) → (5,2)`, финиш `(5,2)`, все 15 строительных площадок (включая постройку на `(5,1)` и `(6,2)`), параметры миссии (`12 ОЗ`, `170 золота`, `6 волн`), импульс Сердца при потере ОЗ (`12 → 11 ОЗ`, `LeakPulseCount == 1`, затухание) и зазор `≥ 15 px` до `Начать волну` на всех 10 профилях и safe areas.
- Проверены запуск узла 2 с карты кампании, переход по кнопке «Следующая миссия» после победы в Святилище и `Continue` из существующего сейва Моста (как legacy `Docs/review/BRIDGE/heart-wave-6-preparation.json` на волне 6 с 6 башнями, так и актуального `bridge-between-islands-v3`).

| Проверка | Результат |
| --- | --- |
| EditMode, полный набор | **1513 / 1513**, 0 failed / 0 skipped / 0 inconclusive · [XML](reports/EditMode.xml.gz) |
| EditMode, прицельный (`BattlefieldHybridEditModeTests`) | **37 / 37**, 0 failed / 0 skipped / 0 inconclusive · [XML](reports/Focused-EditMode.xml.gz) |
| PlayMode, полный набор | **261 / 261**, 0 failed / 0 skipped / 0 inconclusive · [XML](reports/PlayMode.xml.gz) |
| PlayMode, профили 20:9 и 16:10 (`BridgeHeartAltarPlayModeTests`) | **5 / 5**, 0 failed / 0 skipped / 0 inconclusive · [XML](reports/Profiles.xml.gz) |
| Статические проверки (`run-static-checks.sh`) | **38 / 38** + version/packages/`.meta`/GUID/asmdef PASS · [Лог](reports/Static.txt) |
| Повторная сборка арта и префаба + `ValidateProject` | 6/6 SHA-256 совпали, `ValidateProject: PASS` · [Лог](reports/Roundtrip.txt) |
| `git diff --check` | PASS |

В приложенных XML локальные пути нормализованы.

### Команды воспроизведения

```bash
report="$PWD/TestResults/BRIDGE-HEART"
editor=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
mkdir -p "$report/after" "$report/clip" "$report/profiles"

python3 ArtSource/BridgeHeartAltar/prepare_bridge_altar.py
python3 ArtSource/UI/InkAndLanterns/render_campaign_map.py
caffeinate -dis "$editor" -batchmode -nographics -quit -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation \
  -executeMethod Veilward.Editor.BattleSceneBuilder.RebuildBridgeMission -logFile "$report/Rebuild.log"
caffeinate -dis "$editor" -batchmode -nographics -quit -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation \
  -executeMethod Veilward.Editor.IosBuild.ValidateProject -logFile "$report/Validate.log"
caffeinate -dis "$editor" -batchmode -nographics -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation \
  -runTests -testPlatform EditMode -testFilter BattlefieldHybridEditModeTests \
  -testResults "$report/Focused-EditMode.xml" -logFile "$report/Focused-EditMode.log"
caffeinate -dis "$editor" -batchmode -nographics -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation \
  -runTests -testPlatform EditMode -testResults "$report/EditMode.xml" -logFile "$report/EditMode.log"
VEILWARD_BRIDGE_HEART_CAPTURE_DIR="$report/after" VEILWARD_BRIDGE_HEART_CLIP_DIR="$report/clip" \
  caffeinate -dis "$editor" -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation \
  -runTests -testPlatform PlayMode -screen-width 1600 -screen-height 900 \
  -testResults "$report/PlayMode.xml" -logFile "$report/PlayMode.log"
VEILWARD_BRIDGE_HEART_CAPTURE_DIR="$report/profiles" VEILWARD_BRIDGE_HEART_CAPTURE_PROFILES=1 \
  caffeinate -dis "$editor" -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation \
  -runTests -testPlatform PlayMode -screen-width 1600 -screen-height 900 \
  -testFilter BridgeHeartAltarPlayModeTests \
  -testResults "$report/Profiles.xml" -logFile "$report/Profiles.log"
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
git diff --check
```

## NOT VERIFIED / BLOCKED

- Финальное дизайн-ревью и измерения производительности/читаемости на физическом телефоне (iPhone / Android) отложены до общего prerelease QA ([#53](https://github.com/AlexeyKravtsov95/Veilward/issues/53) · [#54](https://github.com/AlexeyKravtsov95/Veilward/issues/54) · [#55](https://github.com/AlexeyKravtsov95/Veilward/issues/55)).
- Самостоятельный merge PR не выполняется; требуется независимое ревью и решение владельца.
