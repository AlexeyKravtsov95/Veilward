# ART.REWORK.1d — рисованный STEAM L1–L3 («Чернила и фонари»)

Refs #115, Refs #44, Refs #100. [Спецификация и регрессии](../../ART_REWORK_1D_STEAM.md) · [Мастера и запросы генерации](../../../ArtSource/InkAndLanterns/Prompts.md).

## VERIFIED

- **Художественный результат (STEAM L1–L3):** три самостоятельных рисованных уровня гибридной башни «Туманная лисица» (Пламя + Прилив) в стиле «Чернила и фонари» (выразительные тушевые контуры, индиго и нефрит, молочно-кремовый пар, сдержанная тёплая кораллово-золотая сердцевина и холодные аква-водяные контуры). Грациозная стоящая Туманная лисица с выразительным читаемым лисьим лицом, пушистыми облачными хвостами и ритуальной курильницей стоит у открытой ритуальной чаши пара, над которой поднимается крупный тушевой облачный завиток. Без крыш, звонниц, ветряных арок, каменных обелисков и промышленных труб — крупные формы уверенно различаются на целом игровом экране рядом со всеми четырьмя принятыми семействами (FLAME, TIDE, GALE, STONE):
  - **L1:** компактная круглая каменная чаша-курильница на трёх индиго-бронзовых ножках с тёплым кораллово-золотым очагом внизу, светящейся бирюзовой водой и ритуальным шнуром с кольцом; единый S-образный спиральный завиток молочно-кремового пара с аква-бирюзовыми линиями; юная стоящая Туманная лисица в коротком индиго-нефритовом хаори с кремовым облачным воротником, одним облачным хвостом с тёплой сердцевиной и бронзовым черпаком-курильницей;
  - **L2:** широкая двухъярусная нефритово-бронзовая чаша-курильница с открытой золотой решёткой жара, аква-бирюзовой чашей и парными бронзовыми ручками-завитками с коралловыми кистями; широкий двойной облачный гребень-завиток с тёплым кораллово-золотым ядром; старшая грациозная Туманная лисица с нефритово-золотой заколкой, развевающимся облачным шарфом, двумя облачными хвостами и изогнутым жезлом-курильницей;
  - **L3:** величественное ступенчатое святилище горячих источников с парными бирюзовыми сливами воды, центральной позолоченной чашей-лотосом над ярким кораллово-золотым жаром и раскрытым бронзово-нефритовым венцом-подставкой по бокам (без крыши/арки); парадный трёхзавитковый облачный венец-шлейф с тёплой кораллово-золотой сферой в золотом кольце; верховная церемониальная Туманная лисица в золотой облачной диадеме, многослойном индиго-нефритовом облачении с золотой каймой, с тремя веерными облачными хвостами и позолоченным жезлом-курильницей.
- **Слоистые ассеты, переносимость и повторяемость (сохранение P3 #109 / PR #114):** 3 исходных мастера сохранены без перекодирования в `ArtSource/InkAndLanterns/Masters/Steam{1..3}.jpg`. Извлечение 9 RGBA-спрайтов (`Steam{1..3}{Shrine,Plume,Spirit}.png`) выполняется `python3.12 ArtSource/InkAndLanterns/prepare_sprites.py --family steam` в зафиксированном окружении **`Pillow 12.3.0`, `zlib 1.2.12`, `libjpeg_turbo 3.1.4.1`** без перегенерации прежних 39 PNG FLAME/TIDE/GALE/STONE/Shade/Warden. Строгие SHA-256 всех 48 поставленных PNG записаны в `ArtSource/InkAndLanterns/delivery_hashes.json` и проверяются независимо от версии encoder (`--check-hashes`), а строгая byte-identical регенерация (`--check`) и явный semantic RGBA режим (`--check-rgba`, который никогда не объявляется byte-identical PASS) разделены и диагностируются отдельно ([отчёт](reports/sprite-regeneration.json)).
- **Анимация и игровой контракт:** `InkSteamView` независимо анимирует паровой завиток (`PlumeIdlePeriod = 3.2 s`, нижний pivot `0.08`) и Туманную лисицу (`SpiritIdlePeriod = 2.7 s`, сдвинутая фаза) на общем presentation clock (`activeDelta`) без пульсирования root. Реальный `AttackEvent` данной STEAM башни через `FlameModelBinding.ReactToShot` разворачивает лисицу и `Muzzle` у курильницы/жезла в сторону цели (`Aim`), запускает короткий выпад (`0.26 s`) и всплеск парового завитка (`0.36 s`); чужая Steam `StatusPair` реакция от FLAME+TIDE не запускает реакцию STEAM башни (проверено явным PlayMode-тестом `Ar1d04`). Существующий `HybridProjectilePool` (`HybridShotKind.Steam`), `ReactionEffectView` и `ReactionPresentationState` без изменений сохраняют `Intrinsic` и `StatusPair` атрибуцию, primary-inclusive лимит, `HitIndex`, captured target positions (включая lethal target removal) и положительные `AppliedHpLoss`, без beam и второго damage callback. Pause полностью замораживает часы и обе части, `Time.timeScale = 2` численно ускоряет продвижение часов и поз (~2×), первый кадр после Resume не выдаёт скачка (`_skipNextDelta`).
- **Интеграция и границы:** `BattleSceneController` привязывает опциональный `inkSteamLevels[3]`, `FlameModelBinding` узко расширен для `steam` с сохранением FLAME, TIDE, GALE, STONE, прежних перегрузок `ConfigureInk`, `steamLevels` (ART3 FBX) и graybox fallback в не-Ink fixtures. Preview L1 и построенная STEAM L1 используют один production prefab `Steam1.prefab` и общее основание `InkFlameFoundation.asset` на `BuildCellOverlay.IslandSurfaceY = -0.065`. Все 18 башен проходят grounded foundation / projected cell проверку PR #108. Upgrade L1→L2→L3, Sell, Continue, Combat rollback, New Game и выгрузка не оставляют старых моделей, копий материалов и активных binding. Детерминированные production replay traces FLAME и GALE (`Art406`) совпадают с baseline.
- **Проверки и качество (на source SHA `aff0401db56972daa0a469f2a52719f5cf049539`):**
  - `./Scripts/run-static-checks.sh` — **38/38 OK**, Static Unity checks PASS (`version`, `packages`, `.meta`, `GUID`, `Assembly Definitions`). [Static](reports/static.txt)
  - `git diff --check` — PASS.
  - `prepare_sprites.py`: `--check-hashes` (**48/48**), `--check` (**48/48** exact PNG bytes & RGBA в `Pillow 12.3.0 / zlib 1.2.12 / libjpeg_turbo 3.1.4.1`), `--family steam --check` (**9/9**), `--check-rgba` (**48/48**). [Sprite regeneration](reports/sprite-regeneration.json)
  - `unity command script recompile_status` — 0 ошибок (`failed: false`, `compilationFailed: false`). [Compile](reports/compile.json)
  - Двойная повторная генерация `InkBattleArtBuilder.ImportAndBindSteam()` (`RebuildCheck.cs`) — `stable: true`, `unityReserialized: []`, 17 файлов (`Battle.unity`, `Steam1..3.prefab`, все `.meta`) побайтно стабильны; `ValidateSavedBattle()` и `ValidateSavedMainMenu()` — 0 ошибок. [Roundtrip](reports/roundtrip.json)
  - Полный unfiltered **EditMode**: **1339/1339 Passed** (0 Failed, 0 Skipped, 0 Inconclusive, 1339 уникальных). [EditMode](reports/EditMode.json) · [Restored](reports/edit-restored.tsv)
  - Полный unfiltered **PlayMode**: **120/120 Passed** (0 Failed, 0 Skipped, 0 Inconclusive, 120 уникальных). [PlayMode](reports/PlayMode.json)
- **Окружение, Quality / URP и local carry-in:** Unity `6000.3.28f1`, macOS arm64 (`Mac OS X 27.0.1`), Metal, `iOS` target, `Linear`. Все GameView PNG и Play Mode видео сняты в профиле **Quality `Mobile`**, effective URP **`Assets/Settings/Mobile_RPAsset.asset`** (предпочтительный Mobile-профиль; `ProjectSettings/QualitySettings.asset` не изменялся). Четыре локальных carry-in файла (`Assets/Settings/Mobile_RPAsset.asset`, `GrayboxSelection.mat`, `GrayboxTower.mat`, `GrayboxTowerPreview.mat`) сохранены побайтно с исходными SHA-256 и не входят в PR. [Render inputs](reports/render-inputs.json) · [Manifest](manifest.json)

## Бюджет рендеринга и памяти (Before / After)

| Метрика (на 1 башню STEAM) | Before (ART3 3D FBX) | After (ART.REWORK.1d Ink STEAM) |
| --- | --- | --- |
| Meshes / Renderers | 2 MeshFilter / 2 MeshRenderer (body + stencil pass) | 1 MeshFilter + 1 MeshRenderer (`InkFlameFoundation.asset`, shared) + 3 SpriteRenderer |
| Треугольники (L1 / L2 / L3) | 3 392 / 3 632 / 4 176 (вкл. stencil pass) | 44 / 44 / 44 (38 основание + 6 спрайты) |
| Материалы / слоты | 4 слота (`MAT_Art1_Surface`, `MAT_Art1_Glow`, 2× `MAT_Art21_TowerMask`) | 2 общих (`MAT_Art1_Surface`, `Shrine.mat`), 0 новых материалов и шейдеров |
| Проходы stencil 64 | Отдельный дублирующий MeshRenderer pass | Встроено в 1 pass `Shrine.mat` (`_DepthWrite=1`, `_StencilWriteMask=64`, `_Cutoff=0.40`) |
| Runtime material clones | 0 | 0 |
| Managed allocations (`1000 idle` / `1000 shot`) | n/a (статичная модель) | **0 B / 0 B** ([Замер](fixture/events.tsv)) |

### Новые текстуры STEAM (9 RGBA PNG, trilinear, mipmaps + `mipMapsPreserveCoverage`, `isReadable = false`, iOS ASTC 6×6)

| Спрайт | Размер | Pivot (x, y) | Editor RGBA32 + mips | iOS ASTC 6×6 + mips (upper bound) |
| --- | --- | --- | --- | --- |
| `Steam1Shrine.png` | 323×384 | (0.50, 0.03) | 660 724 B | 73 968 B |
| `Steam1Plume.png` | 153×256 | (0.50, 0.08) | 208 492 B | 24 256 B |
| `Steam1Spirit.png` | 292×384 | (0.50, 0.05) | 597 868 B | 67 376 B |
| `Steam2Shrine.png` | 355×384 | (0.50, 0.03) | 726 244 B | 82 032 B |
| `Steam2Plume.png` | 316×256 | (0.50, 0.08) | 431 284 B | 49 408 B |
| `Steam2Spirit.png` | 278×384 | (0.50, 0.05) | 568 924 B | 64 560 B |
| `Steam3Shrine.png` | 381×384 | (0.50, 0.03) | 779 524 B | 87 408 B |
| `Steam3Plume.png` | 250×256 | (0.50, 0.08) | 341 084 B | 39 056 B |
| `Steam3Spirit.png` | 296×384 | (0.50, 0.05) | 606 124 B | 68 528 B |
| **Итого (9 спрайтов)** | ≤ 381×384 | — | **4 920 268 B (4.69 MiB)** | **556 592 B (543.5 KiB)** |

> Примечание: это расчёт декодированного объёма по форматам и счётчики Editor; они не являются замером native iPhone performance/memory/thermal PASS.

## GameView PNG и непрерывное Play Mode видео (Quality `Mobile` / `Assets/Settings/Mobile_RPAsset.asset`)

### Непрерывное Play Mode видео

- [play/gameview.mp4](play/gameview.mp4) — H.264, `1600×900`, `13.400 s`, `201` кадр, полное декодирование FFmpeg PASS ([метаданные](reports/video.json), [покадровый журнал](play/events.tsv)). Показывает на реальной production-сцене Battle (Quality `Mobile`): спокойный idle STEAM L1 (независимое движение парового завитка и Туманной лисицы) рядом с принятыми FLAME, TIDE, GALE и STONE → Upgrade L1 → L2 → L3 → реальный бой с вылетом парового импульса `HybridShotKind.Steam` от курильницы и паровой реакцией → Pause (полная заморозка tick и анимаций) → Resume (продолжение без скачка). Использует явно обозначенный all-open/high-gold fixture на production Battle/камере/UI для демонстрации всех трёх уровней в одном непрерывном ролике.

### Earned flow (штатный New Game → FLAME старт → волны 1–3 → законное открытие `tide` и гибрида STEAM после волны 3 → STEAM L1 → бой с Intrinsic Steam и инспектором → волны 4–5 → Continue → Upgrade L2 → Sell/Continue)

Штатная сессия от `MainMenu → New Game` с естественным стартовым золотом `150`, выбором стартового резонанса `flame`, постройкой двух FLAME L1, прохождением волн 1–3 со штатными применениями Печати Разрыва, законным открытием стихии `tide` через `ElementChoiceController` после волны 3 (без инъекции ресурсов/золота, `130 g`, `14 HP`) — что штатно открывает гибрид **STEAM (Пламя + Прилив)**, постройкой STEAM L1 за `110 g` (остаток `20 g`), реальным боем волны 4 с паровым импульсом, встроенной Steam реакцией и открытым инспектором (`Steam · Innate attack`, `1 hit · 18 HP lost`), прохождением волн 4–5, штатной продажей одного стартового FLAME (`+49 g` → `179 g`), восстановлением через Continue, законным Upgrade L1 → L2 за `165 g` (остаток `14 g`), продажей за `192 g` (`206 g`) и повторным Continue. [Журнал](earned/events.tsv)

| Состояние | Полный GameView PNG |
| --- | --- |
| Preview заработанной STEAM L1 + контекстные метки и дальность | [earned/01-steam-preview.png](earned/01-steam-preview.png) |
| Построенная STEAM L1 и карточка занятой клетки | [earned/02-steam-built-l1.png](earned/02-steam-built-l1.png) |
| Бой: атака STEAM + встроенная Steam реакция + инспектор (`Innate attack`) | [earned/03-steam-shot-intrinsic-inspector.png](earned/03-steam-shot-intrinsic-inspector.png) |
| Улучшенная заработанная STEAM L2 после Continue | [earned/04-steam-upgrade-l2.png](earned/04-steam-upgrade-l2.png) |
| После Sell и повторного Continue | [earned/05-steam-sell-continue.png](earned/05-steam-sell-continue.png) |

### Постановочный fixture (явно обозначен: all-open / 20 000 gold на production Battle)

Не выдаётся за earned flow; используется для одновременного показа STEAM L1–L3 рядом со всеми четырьмя принятыми семействами (FLAME, TIDE, GALE, STONE L1–L3), прямой атаки/реакции с инспектором, плотного боя со Стражем Разрыва и 4 профилей экрана. [Журнал fixture](fixture/events.tsv) · [Журнал profiles](profiles/events.tsv)

| Состояние | Полный GameView PNG |
| --- | --- |
| STEAM L1/L2/L3 рядом с FLAME, TIDE, GALE и STONE L1–L3 (три неперекрывающиеся линии) | [fixture/01-steam-l1-l2-l3-and-four-families.png](fixture/01-steam-l1-l2-l3-and-four-families.png) |
| Выделенные уровни (footprint + карточка) | [L1](fixture/02-steam-l1-selected.png) · [L2](fixture/03-steam-l2-selected.png) · [L3](fixture/04-steam-l3-selected.png) |
| Прямая атака STEAM / Steam реакция / инспектор (`Innate attack`) | [fixture/05-steam-shot-reaction-inspector.png](fixture/05-steam-shot-reaction-inspector.png) |
| Плотный бой (волна 8): Shade + Страж, HP, 2 значка статусов, перекрытия | [fixture/06-dense-combat-occlusion-boss.png](fixture/06-dense-combat-occlusion-boss.png) |

| Профиль экрана | Safe area | Полный GameView PNG |
| --- | --- | --- |
| Baseline `1600×900` | `(0, 0, 1600, 900)` | [profiles/baseline-1600x900.png](profiles/baseline-1600x900.png) |
| Narrow `1136×640`, DPR 2 | `(0, 0, 1136, 640)` | [profiles/narrow-1136x640.png](profiles/narrow-1136x640.png) |
| Modern `2556×1179`, DPR 3 | inset 132 / 63 | [profiles/modern-2556x1179.png](profiles/modern-2556x1179.png) |
| iPad `2048×1536`, DPR 2 | inset 0 / 40 | [profiles/ipad-2048x1536.png](profiles/ipad-2048x1536.png) |

На всех четырёх профилях STEAM L1/L2/L3 различимы по крупным формам ритуальных чаш, паровых завитков и выразительным лицам Туманной лисицы рядом с FLAME, TIDE, GALE и STONE; основания сидят в клетках, путь и карточка читаемы без изменения компоновки UI.

## Команды воспроизведения

- Строгая проверка SHA-256 поставленных PNG (не зависит от версии Pillow/zlib): `python3.12 ArtSource/InkAndLanterns/prepare_sprites.py --check-hashes`
- Строгая byte-identical регенерация в заявленном окружении (`Pillow 12.3.0 / zlib 1.2.12 / libjpeg_turbo 3.1.4.1`): `python3.12 ArtSource/InkAndLanterns/prepare_sprites.py --check`
- Явная semantic RGBA диагностика на другом encoder: `python3.12 ArtSource/InkAndLanterns/prepare_sprites.py --check-rgba`
- Статика и diff: `./Scripts/run-static-checks.sh` и `git diff --check`
- Импорт и roundtrip в Unity Editor: `Veilward.Editor.InkBattleArtBuilder.ImportAndBindSteam()` и `unity command script eval -- --file Docs/review/ART.REWORK.1d/tools/RebuildCheck.cs`
- Полный EditMode: `./Scripts/run-edit-mode-tests.sh` (с сохранением и восстановлением 12 builder-test файлов, список в `reports/edit-restored.tsv`)
- Полный PlayMode: `./Scripts/run-play-mode-tests.sh`
- Read-only проверка поставки без запуска Unity: `./Docs/review/ART.REWORK.1d/verify_delivery.py --decode-video` (с `--require-capture-inputs` проверяет наличие точных 4 локальных carry-in файлов со съёмки).

## NOT VERIFIED / BLOCKED

- Физические iPhone / iPad, реальный touch/safe area на железе, native GPU/memory/thermal profiling: **Deferred to prerelease QA #53/#54/#55**. Использование профиля `Mobile` (`Assets/Settings/Mobile_RPAsset.asset`) в Unity Editor Play Mode обеспечивает сопоставимость рендера, но не является physical device PASS.
- Независимое техническое и визуальное review и подтверждение владельца по PR и правам на AI-generated мастера ожидаются; self-merge и релиз не выполнялись.
- Оставшееся семейство (`STORM`), итоговая приёмка врагов (`#46`), музыка (`#49`), локализация (`#50`) и обучение (`#51`) вне scope данного PR.
