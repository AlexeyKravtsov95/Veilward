# ART.REWORK.1c — рисованный STONE L1–L3 («Чернила и фонари»)

Refs #113, Refs #44, Refs #100. [Спецификация и регрессии](../../ART_REWORK_1C_STONE.md) · [Мастера и запросы генерации](../../../ArtSource/InkAndLanterns/Prompts.md).

## VERIFIED

- **Художественный результат (STONE L1–L3):** три самостоятельных рисованных уровня «Осколочной печати» в стиле «Чернила и фонари» (тушевые контуры, индиго и нефрит, массивные каменные серо-песочные и сланцевые плиты, кремовые пергаментные печати `ofuda` с коралловыми знаками, античная бронза/золото и тёплое янтарно-золотое свечение в трещинах камня). Выразительный тяжёлый дух-хранитель расколотой печати с собственным лицом/резной полумаской и каменным молотом стоит у низкого монолитного святилища каменных плит, а над ложем святилища парит расколотая каменная печать. Без крыш, звонниц и воздушных арок — крупные формы уверенно различаются на целом игровом экране и отличаются от FLAME (фонарь + лис), TIDE (звонница + колокол + водяной дух) и GALE (ветряная арка + талисман + крылатый дух):
  - **L1:** низкий ступенчатый каменный постамент-каирн с V-образным ложем, канатом и пергаментной печатью, одиночная гранёная расколотая печать с коралловой руной и коренастый юный дух-хранитель с налобной каменной пластиной и светящимся молотом;
  - **L2:** широкий двухъярусный монолитный алтарь с парными наклонными плитами-контрфорсами, нефритовыми рунами, бронзовыми скобами и пергаментными печатями, трёхчастная расколотая печать с боковыми осколками-крыльями и укреплённый дух-хранитель в рогатой полумаске и каменных наплечниках с двуручным расколотым молотом;
  - **L3:** ступенчатое крепостное святилище с парой высоких внешних монолитов-обелисков, раскрытых как расколотый каменный венец (без крыши/навеса), парадный шестигранный венец-печать с четырьмя парящими осколками в золотом кольце и старший церемониальный дух-хранитель в резном каменно-золотом венце-забрале с императорским расколотым молотом.
- **Слоистые ассеты, переносимость и повторяемость (сохранение P3 #109 / PR #112):** 3 исходных мастера сохранены без перекодирования в `ArtSource/InkAndLanterns/Masters/Stone{1..3}.jpg`. Извлечение 9 RGBA-спрайтов (`Stone{1..3}{Shrine,Seal,Spirit}.png`) выполняется `python3.12 ArtSource/InkAndLanterns/prepare_sprites.py --family stone` в зафиксированном окружении **`Pillow 12.3.0`, `zlib 1.2.12`, `libjpeg_turbo 3.1.4.1`** без перегенерации прежних 30 PNG FLAME/TIDE/GALE/Shade/Warden. Строгие SHA-256 всех 39 поставленных PNG записаны в `ArtSource/InkAndLanterns/delivery_hashes.json` и проверяются независимо от версии encoder (`--check-hashes`), а строгая byte-identical регенерация (`--check`) и явный semantic RGBA режим (`--check-rgba`, который никогда не объявляется byte-identical PASS) разделены и диагностируются отдельно ([отчёт](reports/sprite-regeneration.json)).
- **Анимация и игровой контракт:** `InkStoneView` независимо анимирует парящую расколотую печать (период `3.4 s`, центральный pivot `0.50`) и духа камня (период `3.0 s`, сдвинутая фаза) на общем presentation clock (`activeDelta`) без пульсирования root. Реальный `AttackEvent` через `FlameModelBinding.ReactToShot` разворачивает духа (и `Muzzle` у ударной грани каменного молота) в сторону цели (`Aim`), запускает тяжёлый выпад молотом (`0.28 s`) и сейсмическую отдачу печати (`0.38 s`), а существующий `BasicProjectilePool` выпускает прежний вращающийся угловатый осколок `BasicShotKind.Stone` из `InkStoneView.Muzzle` с наложением `Crack`, снижением брони и сохранённой захваченной целью. Pause полностью замораживает часы и обе части, `Time.timeScale = 2` численно подтверждено ускоряет продвижение часов и поз (~2× за сопоставимое реальное время), а первый кадр после Resume не выдаёт скачка (`_skipNextDelta`, проверено явным assert в `Ar1c04`).
- **Интеграция и границы:** `BattleSceneController` привязывает опциональный `inkStoneLevels[3]`, `FlameModelBinding` узко расширен для `stone` с сохранением FLAME, TIDE, GALE, прежних перегрузок `ConfigureInk`, `stoneLevels` (ART3 FBX) и graybox fallback в не-Ink fixtures. Preview L1 и построенная STONE L1 используют один production prefab `Stone1.prefab` и общее основание `InkFlameFoundation.asset` на `BuildCellOverlay.IslandSurfaceY = -0.065`. Все 18 башен проходят grounded foundation / projected cell проверку PR #108. Upgrade L1→L2→L3, Sell, Continue, Combat rollback, New Game и выгрузка не оставляют старых моделей, копий материалов и активных binding. Детерминированные production replay traces FLAME и GALE (`Art406`) совпадают с baseline.
- **Проверки и качество (на source SHA `ac7ef0e45eecd019899c7aad068e010e23d292fa`):**
  - `./Scripts/run-static-checks.sh` — **38/38 OK**, Static Unity checks PASS (`version`, `packages`, `.meta`, `GUID`, `Assembly Definitions`). [Static](reports/static.txt)
  - `git diff --check` — PASS.
  - `prepare_sprites.py`: `--check-hashes` (**39/39**), `--check` (**39/39** exact PNG bytes & RGBA в `Pillow 12.3.0 / zlib 1.2.12 / libjpeg_turbo 3.1.4.1`), `--family stone --check` (**9/9**), `--check-rgba` (**39/39**). [Sprite regeneration](reports/sprite-regeneration.json)
  - `unity command script recompile_status` — 0 ошибок (`failed: false`, `compilationFailed: false`). [Compile](reports/compile.json)
  - Двойная повторная генерация `InkBattleArtBuilder.ImportAndBindStone()` (`RebuildCheck.cs`) — `stable: true`, `unityReserialized: []`, 17 файлов (`Battle.unity`, `Stone1..3.prefab`, все `.meta`) побайтно стабильны; `ValidateSavedBattle()` и `ValidateSavedMainMenu()` — 0 ошибок. [Roundtrip](reports/roundtrip.json)
  - Полный unfiltered **EditMode**: **1336/1336 Passed** (0 Failed, 0 Skipped, 0 Inconclusive, 1336 уникальных). [EditMode](reports/EditMode.json) · [Restored](reports/edit-restored.tsv)
  - Полный unfiltered **PlayMode**: **118/118 Passed** (0 Failed, 0 Skipped, 0 Inconclusive, 118 уникальных). [PlayMode](reports/PlayMode.json)
- **Окружение и local carry-in:** Unity `6000.3.28f1`, macOS arm64 (`Mac OS X 27.0.1`), Metal, `iOS` target, Quality `PC` (`Assets/Settings/PC_RPAsset.asset`), `Linear`. Четыре локальных carry-in файла (`Assets/Settings/Mobile_RPAsset.asset`, `GrayboxSelection.mat`, `GrayboxTower.mat`, `GrayboxTowerPreview.mat`) сохранены побайтно с исходными SHA-256 и не входят в PR. [Render inputs](reports/render-inputs.json) · [Manifest](manifest.json)

## Бюджет рендеринга и памяти (Before / After)

| Метрика (на 1 башню STONE) | Before (ART3 3D FBX) | After (ART.REWORK.1c Ink STONE) |
| --- | --- | --- |
| Meshes / Renderers | 2 MeshFilter / 2 MeshRenderer (body + stencil pass) | 1 MeshFilter + 1 MeshRenderer (`InkFlameFoundation.asset`, shared) + 3 SpriteRenderer |
| Треугольники (L1 / L2 / L3) | 768 / 944 / 1 168 (вкл. stencil pass) | 44 / 44 / 44 (38 основание + 6 спрайты) |
| Материалы / слоты | 4 слота (`MAT_Art1_Surface`, `MAT_Art1_Glow`, 2× `MAT_Art21_TowerMask`) | 2 общих (`MAT_Art1_Surface`, `Shrine.mat`), 0 новых материалов и шейдеров |
| Проходы stencil 64 | Отдельный дублирующий MeshRenderer pass | Встроено в 1 pass `Shrine.mat` (`_DepthWrite=1`, `_StencilWriteMask=64`, `_Cutoff=0.40`) |
| Runtime material clones | 0 | 0 |
| Managed allocations (`1000 idle` / `1000 shot`) | n/a (статичная модель) | **0 B / 0 B** ([Замер](fixture/events.tsv)) |

### Новые текстуры STONE (9 RGBA PNG, trilinear, mipmaps + `mipMapsPreserveCoverage`, `isReadable = false`, iOS ASTC 6×6)

| Спрайт | Размер | Pivot (x, y) | Editor RGBA32 + mips | iOS ASTC 6×6 + mips (upper bound) |
| --- | --- | --- | --- | --- |
| `Stone1Shrine.png` | 348×384 | (0.50, 0.03) | 712 468 B | 79 472 B |
| `Stone1Seal.png` | 234×256 | (0.50, 0.50) | 319 260 B | 36 368 B |
| `Stone1Spirit.png` | 290×384 | (0.50, 0.05) | 593 644 B | 67 120 B |
| `Stone2Shrine.png` | 390×384 | (0.50, 0.03) | 798 328 B | 89 200 B |
| `Stone2Seal.png` | 297×256 | (0.50, 0.50) | 405 108 B | 46 416 B |
| `Stone2Spirit.png` | 352×384 | (0.50, 0.05) | 720 868 B | 81 008 B |
| `Stone3Shrine.png` | 351×384 | (0.50, 0.03) | 717 844 B | 81 008 B |
| `Stone3Seal.png` | 269×256 | (0.50, 0.50) | 366 804 B | 42 000 B |
| `Stone3Spirit.png` | 331×384 | (0.50, 0.05) | 677 044 B | 76 528 B |
| **Итого (9 спрайтов)** | ≤ 390×384 | — | **5 311 368 B (5.07 MiB)** | **599 120 B (585.1 KiB)** |

> Примечание: это расчёт декодированного объёма по форматам и счётчики Editor; они не являются замером native iPhone performance/memory.

## GameView PNG и непрерывное Play Mode видео

### Непрерывное Play Mode видео

- [play/gameview.mp4](play/gameview.mp4) — H.264, `1600×900`, `13.133 s`, `197` кадров, полное декодирование FFmpeg PASS ([метаданные](reports/video.json), [покадровый журнал](play/events.tsv)). Показывает на реальной production-сцене Battle: спокойный idle STONE L1 (независимое тяжёлое парение печати и собранное движение духа камня) рядом с новыми FLAME, TIDE и GALE → Upgrade L1 → L2 → L3 → реальный бой с вылетом вращающегося осколка STONE от ударной грани молота, попаданием и `Crack` → Pause (полная заморозка tick и анимаций) → Resume (продолжение без скачка). Использует явно обозначенный all-open/high-gold fixture на production Battle/камере/UI для демонстрации всех трёх уровней в одном непрерывном ролике.

### Earned flow (штатный New Game → волны 1–3 → законное открытие `stone` после 3-й волны → STONE L1 → бой с `Crack` → Continue → Upgrade L2 → Sell/Continue)

Штатная сессия от `MainMenu → New Game` с естественным стартовым золотом `150`, выбором стартового резонанса `gale`, прохождением волн 1–3, законным открытием стихии `stone` через `ElementChoiceController` после волны 3 (без инъекции ресурсов/золота), штатной продажей одного стартового GALE (`+56 g` → `141 g`), постройкой STONE L1 за `90 g` (остаток `51 g`), реальным боем волны 4 с вылетом осколка STONE и статусом `Crack`, завершением волны 4, штатной продажей оставшегося GALE (`+56 g` → `142 g`), восстановлением через Continue, законным Upgrade L1 → L2 за `135 g` (остаток `7 g`), продажей за `157 g` (`164 g`) и повторным Continue. [Журнал](earned/events.tsv)

| Состояние | Полный GameView PNG |
| --- | --- |
| Preview STONE L1 + контекстные метки и дальность | [earned/01-stone-preview.png](earned/01-stone-preview.png) |
| Построенная STONE L1 и карточка занятой клетки | [earned/02-stone-built-l1.png](earned/02-stone-built-l1.png) |
| Бой: вылет осколка STONE от молота + значок `Crack` | [earned/03-stone-shot-crack.png](earned/03-stone-shot-crack.png) |
| Улучшенная заработанная STONE L2 после Continue | [earned/04-stone-upgrade-l2.png](earned/04-stone-upgrade-l2.png) |
| После Sell и повторного Continue (чистая карта) | [earned/05-stone-sell-continue.png](earned/05-stone-sell-continue.png) |

### Постановочный fixture (явно обозначен: all-open / 20 000 gold на production Battle)

Не выдаётся за earned flow; используется для одновременного показа STONE L1–L3 рядом с новыми FLAME L1–L3, TIDE L1–L3 и GALE L1–L3, плотного боя со Стражем Разрыва и 4 профилей экрана. [Журнал fixture](fixture/events.tsv) · [Журнал profiles](profiles/events.tsv)

| Состояние | Полный GameView PNG |
| --- | --- |
| STONE L1/L2/L3 рядом с FLAME, TIDE и GALE L1–L3 (три неперекрывающиеся линии) | [fixture/01-stone-l1-l2-l3-and-flame-tide-gale.png](fixture/01-stone-l1-l2-l3-and-flame-tide-gale.png) |
| Выделенные уровни (footprint + карточка) | [L1](fixture/02-stone-l1-selected.png) · [L2](fixture/03-stone-l2-selected.png) · [L3](fixture/04-stone-l3-selected.png) |
| Выстрел STONE / попадание / `Crack` | [fixture/05-stone-shot-impact-crack.png](fixture/05-stone-shot-impact-crack.png) |
| Плотный бой (волна 8): Shade + Страж, HP, 2 значка статусов, перекрытия | [fixture/06-dense-combat-occlusion-boss.png](fixture/06-dense-combat-occlusion-boss.png) |

| Профиль экрана | Safe area | Полный GameView PNG |
| --- | --- | --- |
| Baseline `1600×900` | `(0, 0, 1600, 900)` | [profiles/baseline-1600x900.png](profiles/baseline-1600x900.png) |
| Narrow `1136×640`, DPR 2 | `(0, 0, 1136, 640)` | [profiles/narrow-1136x640.png](profiles/narrow-1136x640.png) |
| Modern `2556×1179`, DPR 3 | inset 132 / 63 | [profiles/modern-2556x1179.png](profiles/modern-2556x1179.png) |
| iPad `2048×1536`, DPR 2 | inset 0 / 40 | [profiles/ipad-2048x1536.png](profiles/ipad-2048x1536.png) |

На всех четырёх профилях STONE L1/L2/L3 различимы по крупным монолитным формам, лицам/маскам и печатям рядом с FLAME, TIDE и GALE, основания сидят в клетках, путь и карточка читаемы без изменения компоновки UI.

## Команды воспроизведения

- Строгая проверка SHA-256 поставленных PNG (не зависит от версии Pillow/zlib): `python3.12 ArtSource/InkAndLanterns/prepare_sprites.py --check-hashes`
- Строгая byte-identical регенерация в заявленном окружении (`Pillow 12.3.0 / zlib 1.2.12 / libjpeg_turbo 3.1.4.1`): `python3.12 ArtSource/InkAndLanterns/prepare_sprites.py --check`
- Явная semantic RGBA диагностика на другом encoder: `python3.12 ArtSource/InkAndLanterns/prepare_sprites.py --check-rgba`
- Статика и diff: `./Scripts/run-static-checks.sh` и `git diff --check`
- Импорт и roundtrip в Unity Editor: `Veilward.Editor.InkBattleArtBuilder.ImportAndBindStone()` и `unity command script eval -- --file Docs/review/ART.REWORK.1c/tools/RebuildCheck.cs`
- Полный EditMode: `./Scripts/run-edit-mode-tests.sh` (с сохранением и восстановлением 12 builder-test файлов, список в `reports/edit-restored.tsv`)
- Полный PlayMode: `./Scripts/run-play-mode-tests.sh`
- Read-only проверка поставки без запуска Unity: `./Docs/review/ART.REWORK.1c/verify_delivery.py --decode-video` (с `--require-capture-inputs` проверяет наличие точных 4 локальных carry-in файлов со съёмки).

## NOT VERIFIED / BLOCKED

- Физические iPhone / iPad, реальный touch/safe area на железе, native GPU/memory/thermal profiling: **Deferred to prerelease QA #53/#54/#55**.
- Независимое техническое и визуальное review и подтверждение владельца по PR и правам на AI-generated мастера ожидаются; self-merge и релиз не выполнялись.
- Остальные семейства (`STEAM`, `STORM`), итоговая приёмка врагов (`#46`) и музыка (`#49`) вне scope данного PR.
