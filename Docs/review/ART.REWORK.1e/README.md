# ART.REWORK.1e — рисованный STORM L1–L3 («Чернила и фонари»)

Refs #117, Refs #44, Refs #100. [Спецификация и регрессии](../../ART_REWORK_1E_STORM.md) · [Мастера и запросы генерации](../../../ArtSource/InkAndLanterns/Prompts.md).

## VERIFIED

- **Художественный результат (STORM L1–L3 — «Грозовой карп», 6/6 семейств):** три самостоятельных рисованных уровня гибридной башни «Грозовой карп» (Прилив + Ветер) — финальное шестое семейство нового рисованного набора «Чернила и фонари» (тушевые контуры, индиго и нефрит, жемчужно-кремовые светлые акценты, направленное движение плавников и лент ветра, сдержанные аква-золотые грозовые дуги). Живой небесный карп с читаемым лицом, глазами и усиками поднимается из водно-каменного пьедестала-водоворота без крыш, звонниц, ветряных арок, чаш-курильниц и промышленных электроустановок; крупные формы и поза уверенно различаются на целом игровом экране в полной линейке всех шести семейств (FLAME, TIDE, GALE, STONE, STEAM, STORM):
  - **L1 (Молодой восходящий карп):** компактный низкий ступенчатый водно-каменный пьедестал-водоворот с нефритовым гребнем волны и ритуальной верёвкой; дугообразный ветро-грозовой завиток с тонкими аква-золотыми искрами; молодой гибкий карп, восходящий по диагонали вперёд-вправо, с выразительным светлым лицом, крупными глазами, парными усиками и раздвоенным хвостом;
  - **L2 (Карп в S-позе с раскрытыми плавниками):** широкий двухъярусный восьмигранный нефритово-индиговый водоворот с парными боковыми вихрями воды и бронзовыми зажимами с талисманами; широкая симметричная крыловидная C-дуга ветра и молний; взрослый карп в выразительной высокой S-позе с широко раскрытыми веерными плавниками-крыльями, золотым спинным гребнем и длинным шёлковым хвостом;
  - **L3 (Царственный карп с открытым грозовым венцом):** величественный трёхъярусный храмовый водоворот-водопад из индиго-камня и нефритовых каскадов с золотыми накладками и ветряными печатями; парадный открытый (полый в центре, не сплошная стена) круговой грозовой венец из небесных облачных лент и сдержанных золотисто-аква разрядов; царственный развернувшийся карп-дракон с благородным лицом, парой золотых рожков, длинными усиками, многослойными плавниками и тройным веерным хвостом.
- **Слоистые ассеты, обоснование разделения и повторяемость:** каждый уровень разделён на 3 слоя по кинематической роли: `Base` (pivot `(0.50, 0.03)` — заземлённый неподвижный водоворот-пьедестал), `Crest` (pivot `(0.50, 0.50)` — задний вихрь ветра/грозовой венец с собственным idle и коротким импульсом) и `Carp` (pivot `(0.50, 0.14)` — передний живой карп с независимым парением, `Aim` к цели, выпадом и точкой `Muzzle` у морды/усиков). 3 исходных мастера сохранены без перекодирования в `ArtSource/InkAndLanterns/Masters/Storm{1..3}.jpg`. Извлечение 9 RGBA-спрайтов (`Storm{1..3}{Base,Crest,Carp}.png`) выполняется `python3.12 ArtSource/InkAndLanterns/prepare_sprites.py --family storm` в зафиксированном окружении **`Pillow 12.3.0`, `zlib 1.2.12`, `libjpeg_turbo 3.1.4.1`** без перегенерации прежних 48 PNG FLAME/TIDE/GALE/STONE/STEAM/Shade/Warden. Строгие SHA-256 всех 57 поставленных PNG записаны в `ArtSource/InkAndLanterns/delivery_hashes.json` и проверяются независимо от версии encoder (`--check-hashes`), а строгая byte-identical регенерация (`--check`) и явный semantic RGBA режим (`--check-rgba`, не объявляемый byte-identical PASS) разделены ([отчёт](reports/sprite-regeneration.json)).
- **Анимация и игровой контракт:** `InkStormView` независимо анимирует грозовой венец (`CrestIdlePeriod = 3.1 s`) и небесного карпа (`CarpIdlePeriod = 2.4 s`, сдвинутая фаза) на общем presentation clock (`activeDelta`) без пульсирования root. Реальный `AttackEvent` данной STORM башни через `FlameModelBinding.ReactToShot` разворачивает карпа и `Muzzle` в сторону цели (`Aim`) и запускает короткий выпад (`0.24 s`) + импульс венца (`0.34 s`), причём launch position захватывается в `HybridProjectilePool` (`HybridShotKind.Storm`) до дальнейшего движения модели в последующих кадрах; чужая Storm `StatusPair` реакция от TIDE+GALE не запускает реакцию STORM башни (подтверждено `Ar1e04`). Существующий `HybridProjectilePool` (`HybridShotKind.Storm`), `ReactionEffectView` и `ReactionPresentationState` без изменений сохраняют `Intrinsic` (без Wet/Gust, primary не бьётся повторно, до 2 distinct secondary hits по `HitIndex`, `AppliedHpLoss > 0`, cooldown, случай без соседей) и `StatusPair` атрибуцию, captured positions после lethal/removal, без beam и второго damage callback. Pause полностью замораживает часы и обе части, `Time.timeScale = 2` численно ускоряет продвижение часов и поз (~2×), первый кадр после Resume не выдаёт скачка (`_skipNextDelta`), а переход в terminal result / `ReturnToMenu` / `NewGame` при активном shot response не оставляет моделей и анимаций.
- **Интеграция и границы:** `BattleSceneController` привязывает опциональный `inkStormLevels[3]`, `FlameModelBinding` узко расширен для `storm` с сохранением всех пяти прежних Ink-семейств, всех пяти прежних перегрузок `ConfigureInk`, legacy `stormLevels` (ART3 FBX) и graybox fallback. Preview L1 и построенная STORM L1 используют один production prefab `Storm1.prefab` и общее основание `InkFlameFoundation.asset` на `BuildCellOverlay.IslandSurfaceY = -0.065`. Все 18 башен проходят grounded foundation / projected cell проверку PR #108 (`Art105`). Upgrade L1→L2→L3, Sell, Continue, Combat rollback, New Game, terminal result и выгрузка не оставляют старых моделей, копий материалов и активных binding. Детерминированные production replay traces FLAME и GALE (`Art406`) совпадают с baseline.
- **Проверки и качество (на source SHA `1c85026320014568fddadf374a16a34c3602e347`):**
  - `./Scripts/run-static-checks.sh` — **38/38 OK**, Static Unity checks PASS (`version`, `packages`, `.meta`, `GUID`, `Assembly Definitions`). [Static](reports/static.txt)
  - `git diff --check` — PASS.
  - `prepare_sprites.py`: `--check-hashes` (**57/57**), `--check` (**57/57** exact PNG bytes & RGBA в `Pillow 12.3.0 / zlib 1.2.12 / libjpeg_turbo 3.1.4.1`), `--family storm --check` (**9/9**), `--check-rgba` (**57/57**). [Sprite regeneration](reports/sprite-regeneration.json)
  - `unity command script recompile_status` — 0 ошибок (`failed: false`, `compilationFailed: false`). [Compile](reports/compile.json)
  - Двойная повторная генерация `InkBattleArtBuilder.ImportAndBindStorm()` (`RebuildCheck.cs`) — `stable: true`, `unityReserialized: []`, 17 файлов (`Battle.unity`, `Storm1..3.prefab`, все `.meta`) побайтно стабильны; `ValidateSavedBattle()` и `ValidateSavedMainMenu()` — 0 ошибок. [Roundtrip](reports/roundtrip.json)
  - Полный unfiltered **EditMode**: **1342/1342 Passed** (0 Failed, 0 Skipped, 0 Inconclusive, 1342 уникальных). [EditMode](reports/EditMode.json) · [Restored](reports/edit-restored.tsv)
  - Полный unfiltered **PlayMode**: **122/122 Passed** (0 Failed, 0 Skipped, 0 Inconclusive, 122 уникальных). [PlayMode](reports/PlayMode.json)
- **Окружение, Quality / URP и local carry-in:** Unity `6000.3.28f1`, macOS arm64 (`Mac OS X 27.0.1`), Metal, `iOS` target, `Linear`. Все GameView PNG и Play Mode видео сняты в профиле **Quality `Mobile`**, effective URP **`Assets/Settings/Mobile_RPAsset.asset`** (`ProjectSettings/QualitySettings.asset` не изменялся). Четыре локальных carry-in файла (`Assets/Settings/Mobile_RPAsset.asset`, `GrayboxSelection.mat`, `GrayboxTower.mat`, `GrayboxTowerPreview.mat`) сохранены побайтно с исходными SHA-256 и не входят в PR; 93 virtual package dependencies вынесены отдельно в `virtualInputs` и не заявляются как hash-проверенные bytes. [Render inputs](reports/render-inputs.json) · [Manifest](manifest.json)

## Бюджет рендеринга и памяти (Before / After)

| Метрика (на 1 башню STORM) | Before (ART3 3D FBX) | After (ART.REWORK.1e Ink STORM) |
| --- | --- | --- |
| Meshes / Renderers | 2 MeshFilter / 2 MeshRenderer (body + stencil pass) | 1 MeshFilter + 1 MeshRenderer (`InkFlameFoundation.asset`, shared) + 3 SpriteRenderer |
| Треугольники (L1 / L2 / L3) | 1 904 / 2 336 / 2 824 (вкл. stencil pass) | 44 / 44 / 44 (38 основание + 6 спрайты) |
| Материалы / слоты | 4 слота (`MAT_Art1_Surface`, `MAT_Art1_Glow`, 2× `MAT_Art21_TowerMask`) | 2 общих (`MAT_Art1_Surface`, `Shrine.mat`), 0 новых материалов и шейдеров |
| Проходы stencil 64 | Отдельный дублирующий MeshRenderer pass | Встроено в 1 pass `Shrine.mat` (`_DepthWrite=1`, `_StencilWriteMask=64`, `_Cutoff=0.40`) |
| Runtime material clones | 0 | 0 |
| Managed allocations (`1000 idle` / `1000 shot`) | n/a (статичная модель) | **0 B / 0 B** ([Замер](fixture/events.tsv)) |

### Новые текстуры STORM (9 RGBA PNG, trilinear, mipmaps + `mipMapsPreserveCoverage`, `isReadable = false`, iOS ASTC 6×6)

| Спрайт | Размер | Pivot (x, y) | Editor RGBA32 + mips | iOS ASTC 6×6 + mips (upper bound) |
| --- | --- | --- | --- | --- |
| `Storm1Base.png` | 430×384 | (0.50, 0.03) | 880 168 B | 98 384 B |
| `Storm1Crest.png` | 243×256 | (0.50, 0.50) | 331 228 B | 38 096 B |
| `Storm1Carp.png` | 273×384 | (0.50, 0.14) | 558 556 B | 63 024 B |
| `Storm2Base.png` | 512×384 | (0.50, 0.03) | 1 048 572 B | 117 680 B |
| `Storm2Crest.png` | 293×256 | (0.50, 0.50) | 399 604 B | 45 632 B |
| `Storm2Carp.png` | 231×384 | (0.50, 0.14) | 472 168 B | 53 680 B |
| `Storm3Base.png` | 491×384 | (0.50, 0.03) | 1 004 704 B | 112 224 B |
| `Storm3Crest.png` | 236×256 | (0.50, 0.50) | 322 076 B | 37 056 B |
| `Storm3Carp.png` | 218×384 | (0.50, 0.14) | 446 104 B | 50 832 B |
| **Итого (9 спрайтов)** | ≤ 512×384 | — | **5 463 180 B (5.21 MiB)** | **616 608 B (602.2 KiB)** |

> Примечание: это расчёт декодированного объёма по форматам и счётчики Editor; они не являются замером native iPhone GPU/memory/thermal PASS.

## GameView PNG и непрерывное Play Mode видео (Quality `Mobile` / `Assets/Settings/Mobile_RPAsset.asset`)

### Непрерывное Play Mode видео

- [play/gameview.mp4](play/gameview.mp4) — H.264, `1600×900`, `13.733 s`, `206` кадров, полное декодирование FFmpeg PASS ([метаданные](reports/video.json), [покадровый журнал](play/events.tsv)). Показывает на реальной production-сцене Battle (Quality `Mobile`): спокойный idle STORM L1 (независимое движение грозового венца и карпа) рядом со всеми пятью принятыми семействами (FLAME, TIDE, GALE, STONE, STEAM) → Upgrade L1 → L2 → L3 → реальный бой с вылетом грозового разряда `HybridShotKind.Storm` от морды/усиков карпа и цепной реакцией → Pause (полная заморозка tick и анимаций) → Resume (продолжение без скачка). Использует явно обозначенный all-open/high-gold fixture на production Battle/камере/UI для демонстрации всех трёх уровней в одном непрерывном ролике.

### Earned flow (штатный New Game → GALE старт → волны 1–3 → законное открытие `tide` и гибрида STORM после волны 3 → STORM L1 → бой с Intrinsic Storm цепью и инспектором → волны 4–6 → Continue → Upgrade L2 → Sell/Continue)

Штатная сессия от `MainMenu → New Game` с естественным стартовым золотом `150`, выбором стартового резонанса `gale`, постройкой двух GALE L1 по маршруту `earned.commands.json`, прохождением волн 1–3 со штатными применениями Печати Разрыва, законным открытием стихии `tide` через `ElementChoiceController` после волны 3 (без инъекции ресурсов/золота, `110 g`, `14 HP`) — что штатно открывает гибрид **STORM (Прилив + Ветер)**, постройкой STORM L1 за `110 g` (остаток `0 g`), реальным боем волны 4 с грозовым зарядом, встроенной Storm цепью по дополнительной цели и открытым инспектором (`Storm · Innate attack`, `1 hit · 6 HP lost`), прохождением волн 4–6 (`190 g`, `13 HP`, `38 kills`), восстановлением через Continue, законным Upgrade L1 → L2 за `165 g` (остаток `25 g`), продажей за `192 g` (`217 g`) и повторным Continue. [Журнал](earned/events.tsv)

| Состояние | Полный GameView PNG |
| --- | --- |
| Preview заработанной STORM L1 + контекстные метки и дальность | [earned/01-storm-preview.png](earned/01-storm-preview.png) |
| Построенная STORM L1 и карточка занятой клетки | [earned/02-storm-built-l1.png](earned/02-storm-built-l1.png) |
| Бой: атака STORM + встроенная Storm цепь + инспектор (`Innate attack`) | [earned/03-storm-shot-intrinsic-chain-inspector.png](earned/03-storm-shot-intrinsic-chain-inspector.png) |
| Улучшенная заработанная STORM L2 после Continue | [earned/04-storm-upgrade-l2.png](earned/04-storm-upgrade-l2.png) |
| После Sell и повторного Continue | [earned/05-storm-sell-continue.png](earned/05-storm-sell-continue.png) |

### Постановочный fixture (явно обозначен: all-open / 20 000–30 000 gold на production Battle)

Не выдаётся за earned flow; используется для одновременного показа полной итоговой линейки всех 6 семейств L1–L3 (18 башен: FLAME, TIDE, GALE, STONE, STEAM, STORM), прямой атаки/цепи с инспектором, плотного боя со Стражем Разрыва и 4 профилей экрана. [Журнал fixture](fixture/events.tsv) · [Журнал profiles](profiles/events.tsv)

| Состояние | Полный GameView PNG |
| --- | --- |
| Полная линейка всех 6 семейств L1/L2/L3 (18 башен в трёх неперекрывающихся рядах) | [fixture/01-all-six-families-l1-l2-l3.png](fixture/01-all-six-families-l1-l2-l3.png) |
| Выделенные уровни STORM (footprint + карточка) | [L1](fixture/02-storm-l1-selected.png) · [L2](fixture/03-storm-l2-selected.png) · [L3](fixture/04-storm-l3-selected.png) |
| Прямая атака STORM / Storm цепь по дополнительной цели / инспектор (`Innate attack`) | [fixture/05-storm-shot-chain-inspector.png](fixture/05-storm-shot-chain-inspector.png) |
| Плотный бой (волна 8): Shade + Страж, HP, 2 значка статусов, перекрытия | [fixture/06-dense-combat-occlusion-boss.png](fixture/06-dense-combat-occlusion-boss.png) |

| Профиль экрана | Safe area | Полный GameView PNG |
| --- | --- | --- |
| Baseline `1600×900` | `(0, 0, 1600, 900)` | [profiles/baseline-1600x900.png](profiles/baseline-1600x900.png) |
| Narrow `1136×640`, DPR 2 | `(0, 0, 1136, 640)` | [profiles/narrow-1136x640.png](profiles/narrow-1136x640.png) |
| Modern `2556×1179`, DPR 3 | inset 132 / 63 | [profiles/modern-2556x1179.png](profiles/modern-2556x1179.png) |
| iPad `2048×1536`, DPR 2 | inset 0 / 40 | [profiles/ipad-2048x1536.png](profiles/ipad-2048x1536.png) |

На всех четырёх профилях STORM L1/L2/L3 различимы по крупным формам водоворота, открытого грозового венца и выразительной позе/лицу Грозового карпа рядом со всеми пятью принятыми семействами; основания сидят в клетках, путь и карточка читаемы без изменения компоновки UI.

## Команды воспроизведения

- Строгая проверка SHA-256 поставленных PNG (не зависит от версии Pillow/zlib): `python3.12 ArtSource/InkAndLanterns/prepare_sprites.py --check-hashes`
- Строгая byte-identical регенерация в заявленном окружении (`Pillow 12.3.0 / zlib 1.2.12 / libjpeg_turbo 3.1.4.1`): `python3.12 ArtSource/InkAndLanterns/prepare_sprites.py --check`
- Явная semantic RGBA диагностика на другом encoder: `python3.12 ArtSource/InkAndLanterns/prepare_sprites.py --check-rgba`
- Статика и diff: `./Scripts/run-static-checks.sh` и `git diff --check`
- Импорт и roundtrip в Unity Editor: `Veilward.Editor.InkBattleArtBuilder.ImportAndBindStorm()` и `unity command script eval --format json -- --file Docs/review/ART.REWORK.1e/tools/RebuildCheck.cs`
- Полный EditMode: `./Scripts/run-edit-mode-tests.sh` (с сохранением и восстановлением 12 builder-test файлов, список в `reports/edit-restored.tsv`)
- Полный PlayMode: `./Scripts/run-play-mode-tests.sh`
- Read-only проверка поставки без запуска Unity: `./Docs/review/ART.REWORK.1e/verify_delivery.py --decode-video` (с `--require-capture-inputs` проверяет наличие точных 4 локальных carry-in файлов со съёмки).

## NOT VERIFIED / BLOCKED

- Физические iPhone / iPad, реальный touch/safe area на железе, native GPU/memory/thermal profiling: **Deferred to prerelease QA #53/#54/#55**. Использование профиля `Mobile` (`Assets/Settings/Mobile_RPAsset.asset`) в Unity Editor Play Mode обеспечивает сопоставимость рендера, но не является physical device PASS.
- Независимое техническое и визуальное review и подтверждение владельца по PR и правам на AI-generated мастера ожидаются; self-merge и релиз не выполнялись.
- Родительские задачи `#44` и `#100` не закрываются автоматически этим PR; итоговая приёмка ART/врагов (`#46`), музыка (`#49`), локализация (`#50`) и обучение (`#51`) выполняются отдельно.
