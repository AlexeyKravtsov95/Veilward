# ART.REWORK.1b — рисованный GALE L1–L3 («Чернила и фонари»)

Refs #111, Refs #44, Refs #100. [Спецификация и регрессии](../../ART_REWORK_1B_GALE.md) · [Мастера и запросы генерации](../../../ArtSource/InkAndLanterns/Prompts.md).

## VERIFIED

- **Художественный результат (GALE L1–L3):** три самостоятельных рисованных уровня «Ветряного талисмана» в стиле «Чернила и фонари» (тушевые контуры, индиго и нефрит, светлые мятно-воздушные акценты в тон снаряду GALE, кремовая ритуальная бумага `ofuda`/`shide` с коралловыми печатями, античная бронза и сдержанное золото). Выразительный крылатый дух-хранитель ветра с читаемым лицом и раскрытым складным веером стоит рядом со святилищем ветряных печатей, а в открытом пролёте арки парит и трепещет ветряной талисман. Крупные формы уверенно различаются на целом игровом экране и отличаются от FLAME (фонарь + лис) и TIDE (звонница + колокол + водяной дух):
  - **L1:** компактный каменный ветряной постамент с открытой аркой-тории, подвесами `shide`, ромбовидным талисманом с коралловой руной и юным духом ветра с перьевыми кисточками и зелёным складным веером;
  - **L2:** расширенное двухъярусное святилище с крыловидными свесами и боковыми стойками `ofuda`, широкий веерообразный талисман из трёх печатей в обрамлении мятных лент и дух-танцовщица ветра с парящими лентами и большим веером с коралловой спиралью;
  - **L3:** ступенчатое ветряное святилище с высокими вертикальными знамёнами `ofuda` и распахнутой крылатой перьевой аркой с золотой ветряной вертушкой на вершине, парадный пятилепестковый талисман-венец и старший хранитель в перьевой короне с ореолом и золочёным веером.
- **Слоистые ассеты, переносимость и повторяемость (учёт P3 #109):** 3 исходных мастера сохранены без перекодирования в `ArtSource/InkAndLanterns/Masters/Gale{1..3}.jpg`. Извлечение 9 RGBA-спрайтов (`Gale{1..3}{Shrine,Talisman,Spirit}.png`) выполняется `python3.12 ArtSource/InkAndLanterns/prepare_sprites.py --family gale` в зафиксированном окружении **`Pillow 12.3.0`, `zlib 1.2.12`, `libjpeg_turbo 3.1.4.1`** без перегенерации прежних 21 PNG FLAME/TIDE/Shade/Warden. Строгие SHA-256 всех 30 поставленных PNG записаны в `ArtSource/InkAndLanterns/delivery_hashes.json` и проверяются независимо от версии encoder (`--check-hashes`), а строгая byte-identical регенерация (`--check`) и явный semantic RGBA режим (`--check-rgba`, который никогда не объявляется byte-identical PASS) разделены и диагностируются отдельно ([отчёт](reports/sprite-regeneration.json)).
- **Анимация и игровой контракт:** `InkGaleView` независимо анимирует парящий талисман (период `2.1 s`, центральный pivot `0.50`) и духа ветра (период `2.5 s`, сдвинутая фаза) на общем presentation clock (`activeDelta`) без пульсирования root. Реальный `AttackEvent` через `FlameModelBinding.ReactToShot` разворачивает духа (и `Muzzle` на кромке веера) в сторону цели (`Aim`), запускает короткий взмах веером (`0.20 s`) и порыв-трепет талисмана (`0.30 s`), а существующий `BasicProjectilePool` выпускает прежний вращающийся мятный полумесяц `BasicShotKind.Gale` из `InkGaleView.Muzzle` с наложением `Gust`, реакциями и сохранённой захваченной целью. Pause полностью замораживает часы и обе части, `Time.timeScale = 2` численно подтверждено ускоряет продвижение часов и поз (~2× за сопоставимое реальное время), а первый кадр после Resume не выдаёт скачка (`_skipNextDelta`, проверено явным assert в `Ar1b04`).
- **Интеграция и границы:** `BattleSceneController` привязывает опциональный `inkGaleLevels[3]`, `FlameModelBinding` узко расширен для `gale` с сохранением FLAME, TIDE, прежних `galeLevels` (ART3 FBX) и graybox fallback в не-Ink fixtures. Preview L1 и построенная GALE L1 используют один production prefab `Gale1.prefab` и общее основание `InkFlameFoundation.asset` на `BuildCellOverlay.IslandSurfaceY = -0.065`. Все 18 башен проходят grounded foundation / projected cell проверку PR #108. Upgrade L1→L2→L3, Sell, Continue, Combat rollback, New Game и выгрузка не оставляют старых моделей, копий материалов и активных binding. Детерминированные production replay traces FLAME и GALE (`Art406`) совпадают с baseline.
- **Проверки и качество:**
  - `./Scripts/run-static-checks.sh` — **38/38 OK**, Static Unity checks PASS (`version`, `packages`, `.meta`, `GUID`, `Assembly Definitions`). [Static](reports/static.txt)
  - `git diff --check` — PASS.
  - `prepare_sprites.py`: `--check-hashes` (**30/30**), `--check` (**30/30** exact PNG bytes & RGBA в `Pillow 12.3.0 / zlib 1.2.12 / libjpeg_turbo 3.1.4.1`), `--family gale --check` (**9/9**), `--check-rgba` (**30/30**). [Sprite regeneration](reports/sprite-regeneration.json)
  - `unity command script recompile` / `recompile_status` — 0 ошибок (`failed: false`, `compilationFailed: false`). [Compile](reports/compile.json)
  - Двойная повторная генерация `InkBattleArtBuilder.ImportAndBindGale()` (`RebuildCheck.cs`) — `stable: true`, `unityReserialized: []`, 17 файлов (`Battle.unity`, `Gale1..3.prefab`, все `.meta`) побайтно стабильны; `ValidateSavedBattle()` и `ValidateSavedMainMenu()` — 0 ошибок. [Roundtrip](reports/roundtrip.json)
  - Полный unfiltered **EditMode**: **1333/1333 Passed** (0 Failed, 0 Skipped, 0 Inconclusive, 1333 уникальных). [EditMode](reports/EditMode.json) · [Restored](reports/edit-restored.tsv)
  - Полный unfiltered **PlayMode**: **116/116 Passed** (0 Failed, 0 Skipped, 0 Inconclusive, 116 уникальных). [PlayMode](reports/PlayMode.json)
- **Окружение и local carry-in:** Unity `6000.3.28f1`, macOS arm64, Metal, `iOS` target, Quality `Mobile`, `Linear`. Четыре локальных carry-in файла (`Assets/Settings/Mobile_RPAsset.asset`, `GrayboxSelection.mat`, `GrayboxTower.mat`, `GrayboxTowerPreview.mat`) сохранены побайтно с исходными SHA-256 и не входят в PR. [Render inputs](reports/render-inputs.json) · [Manifest](manifest.json)

## Бюджет рендеринга и памяти (Before / After)

| Метрика (на 1 башню GALE) | Before (ART3 3D FBX) | After (ART.REWORK.1b Ink GALE) |
| --- | --- | --- |
| Meshes / Renderers | 2 MeshFilter / 2 MeshRenderer (body + stencil pass) | 1 MeshFilter + 1 MeshRenderer (`InkFlameFoundation.asset`, shared) + 3 SpriteRenderer |
| Треугольники (L1 / L2 / L3) | 1 104 / 2 304 / 3 480 (вкл. stencil pass) | 44 / 44 / 44 (38 основание + 6 спрайты) |
| Материалы / слоты | 4 слота (`MAT_Art1_Surface`, `MAT_Art1_Glow`, 2× `MAT_Art21_TowerMask`) | 2 общих (`MAT_Art1_Surface`, `Shrine.mat`), 0 новых материалов и шейдеров |
| Проходы stencil 64 | Отдельный дублирующий MeshRenderer pass | Встроено в 1 pass `Shrine.mat` (`_DepthWrite=1`, `_StencilWriteMask=64`, `_Cutoff=0.40`) |
| Runtime material clones | 0 | 0 |
| Managed allocations (`1000 idle` / `1000 shot`) | n/a (статичная модель) | **0 B / 0 B** ([Замер](fixture/events.tsv)) |

### Новые текстуры GALE (9 RGBA PNG, trilinear, mipmaps + `mipMapsPreserveCoverage`, `isReadable = false`, iOS ASTC 6×6)

| Спрайт | Размер | Pivot (x, y) | Editor RGBA32 + mips | iOS ASTC 6×6 + mips (upper bound) |
| --- | --- | --- | --- | --- |
| `Gale1Shrine.png` | 306×384 | (0.50, 0.03) | 626 380 B | 70 128 B |
| `Gale1Talisman.png` | 180×256 | (0.50, 0.50) | 245 644 B | 27 888 B |
| `Gale1Spirit.png` | 247×384 | (0.50, 0.05) | 504 904 B | 57 520 B |
| `Gale2Shrine.png` | 331×384 | (0.50, 0.03) | 677 044 B | 76 528 B |
| `Gale2Talisman.png` | 265×256 | (0.50, 0.50) | 361 428 B | 41 472 B |
| `Gale2Spirit.png` | 248×384 | (0.50, 0.05) | 507 784 B | 57 648 B |
| `Gale3Shrine.png` | 341×384 | (0.50, 0.03) | 697 684 B | 78 320 B |
| `Gale3Talisman.png` | 164×256 | (0.50, 0.50) | 223 820 B | 25 984 B |
| `Gale3Spirit.png` | 234×384 | (0.50, 0.05) | 478 888 B | 53 680 B |
| **Итого (9 спрайтов)** | ≤ 341×384 | — | **4 323 576 B (4.12 MiB)** | **489 168 B (477.7 KiB)** |

> Примечание: это расчёт декодированного объёма по форматам и счётчики Editor; они не являются замером native iPhone performance/memory.

## GameView PNG и непрерывное Play Mode видео

### Непрерывное Play Mode видео

- [play/gameview.mp4](play/gameview.mp4) — H.264, `1600×900`, `13.333 s`, `200` кадров, полное декодирование FFmpeg PASS ([метаданные](reports/video.json), [покадровый журнал](play/events.tsv)). Показывает на реальной production-сцене Battle: спокойный idle GALE L1 (независимое парение талисмана и движение духа) рядом с новыми FLAME и TIDE → Upgrade L1 → L2 → L3 → реальный бой с вылетом вращающегося полумесяца GALE из кромки веера, попаданием и `Gust` → Pause (полная заморозка tick и анимаций) → Resume (продолжение без скачка). Использует явно обозначенный all-open/high-gold fixture на production Battle/камере/UI для демонстрации всех трёх уровней в одном непрерывном ролике.

### Earned flow (штатный New Game → стартовый резонанс `gale` → волны 1–2 → Upgrade L2 → Sell/Continue)

Штатная сессия от `MainMenu → New Game` с естественным стартовым золотом `150`, выбором стартового резонанса `gale`, постройкой GALE L1 за `80 g` (остаток `70 g`), реальным боем волн 1–2 (доход `120 g` в подготовке волны 3 без инъекции ресурсов), восстановлением через Continue, законным Upgrade L1 → L2 за `120 g`, продажей за `140 g` и повторным Continue. [Журнал](earned/events.tsv)

| Состояние | Полный GameView PNG |
| --- | --- |
| Preview GALE L1 + контекстные метки и дальность | [earned/01-gale-preview.png](earned/01-gale-preview.png) |
| Построенная GALE L1 и карточка занятой клетки | [earned/02-gale-built-l1.png](earned/02-gale-built-l1.png) |
| Бой: вылет полумесяца GALE от веера + значок `Gust` | [earned/03-gale-shot-gust.png](earned/03-gale-shot-gust.png) |
| Улучшенная заработанная GALE L2 после Continue | [earned/04-gale-upgrade-l2.png](earned/04-gale-upgrade-l2.png) |
| После Sell и повторного Continue (чистая карта) | [earned/05-gale-sell-continue.png](earned/05-gale-sell-continue.png) |

### Постановочный fixture (явно обозначен: all-open / 20 000 gold на production Battle)

Не выдаётся за earned flow; используется для одновременного показа GALE L1–L3 рядом с новыми FLAME L1–L3 и TIDE L1–L3, плотного боя со Стражем Разрыва и 4 профилей экрана. [Журнал fixture](fixture/events.tsv) · [Журнал profiles](profiles/events.tsv)

| Состояние | Полный GameView PNG |
| --- | --- |
| GALE L1/L2/L3 рядом с FLAME L1/L2/L3 и TIDE L1/L2/L3 (верх/центр/низ поля) | [fixture/01-gale-l1-l2-l3-and-flame-tide.png](fixture/01-gale-l1-l2-l3-and-flame-tide.png) |
| Выделенные уровни (footprint + карточка) | [L1](fixture/02-gale-l1-selected.png) · [L2](fixture/03-gale-l2-selected.png) · [L3](fixture/04-gale-l3-selected.png) |
| Выстрел GALE / попадание / `Gust` | [fixture/05-gale-shot-impact-gust.png](fixture/05-gale-shot-impact-gust.png) |
| Плотный бой (волна 8): Shade + Страж, HP, 2 значка статусов, перекрытия | [fixture/06-dense-combat-occlusion-boss.png](fixture/06-dense-combat-occlusion-boss.png) |

| Профиль экрана | Safe area | Полный GameView PNG |
| --- | --- | --- |
| Baseline `1600×900` | `(0, 0, 1600, 900)` | [profiles/baseline-1600x900.png](profiles/baseline-1600x900.png) |
| Narrow `1136×640`, DPR 2 | `(0, 0, 1136, 640)` | [profiles/narrow-1136x640.png](profiles/narrow-1136x640.png) |
| Modern `2556×1179`, DPR 3 | inset 132 / 63 | [profiles/modern-2556x1179.png](profiles/modern-2556x1179.png) |
| iPad `2048×1536`, DPR 2 | inset 0 / 40 | [profiles/ipad-2048x1536.png](profiles/ipad-2048x1536.png) |

На всех четырёх профилях GALE L1/L2/L3 различимы по крупным формам рядом с FLAME и TIDE, основания сидят в клетках, путь и карточка читаемы без изменения компоновки UI.

## Команды воспроизведения

- Строгая проверка SHA-256 поставленных PNG (не зависит от версии Pillow/zlib): `python3.12 ArtSource/InkAndLanterns/prepare_sprites.py --check-hashes`
- Строгая byte-identical регенерация в заявленном окружении (`Pillow 12.3.0 / zlib 1.2.12 / libjpeg_turbo 3.1.4.1`): `python3.12 ArtSource/InkAndLanterns/prepare_sprites.py --check`
- Явная semantic RGBA диагностика на другом encoder: `python3.12 ArtSource/InkAndLanterns/prepare_sprites.py --check-rgba`
- Статика и diff: `./Scripts/run-static-checks.sh` и `git diff --check`
- Импорт и roundtrip в Unity Editor: `Veilward.Editor.InkBattleArtBuilder.ImportAndBindGale()` и `unity command script eval -- --file Docs/review/ART.REWORK.1b/tools/RebuildCheck.cs`
- Полный EditMode: `./Scripts/run-edit-mode-tests.sh` (с сохранением и восстановлением 12 builder-test файлов, список в `reports/edit-restored.tsv`)
- Полный PlayMode: `./Scripts/run-play-mode-tests.sh`
- Read-only проверка поставки без запуска Unity: `./Docs/review/ART.REWORK.1b/verify_delivery.py --decode-video` (с `--require-capture-inputs` проверяет наличие точных 4 локальных carry-in файлов со съёмки).

## NOT VERIFIED / BLOCKED

- Физические iPhone / iPad, реальный touch/safe area на железе, native GPU/memory/thermal profiling: **Deferred to prerelease QA #53/#54/#55**.
- Независимое техническое и визуальное review и подтверждение владельца по PR и правам на AI-generated мастера ожидаются; self-merge и релиз не выполнялись.
- Остальные семейства (`STONE`, `STEAM`, `STORM`), итоговая приёмка врагов (`#46`) и музыка (`#49`) вне scope данного PR.
