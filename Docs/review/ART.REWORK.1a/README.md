# ART.REWORK.1a — рисованный TIDE L1–L3 («Чернила и фонари»)

Refs #109, Refs #44, Refs #100. [Спецификация и регрессии](../../ART_REWORK_1A_TIDE.md) · [Мастера и запросы генерации](../../../ArtSource/InkAndLanterns/Prompts.md).

## VERIFIED

- **Художественный результат (TIDE L1–L3):** три самостоятельных рисованных уровня «Колокола прилива» в стиле «Чернила и фонари» (индиго, нефрит, аквамариновые водные блики, античная бронза и сдержанное золото). Выразительный водяной дух-хранитель с читаемым лицом стоит рядом со святилищем-звонницей; подвесной бронзовый колокол висит в открытом пролёте арки. Крупные формы различаются на целом игровом экране: L1 — компактная арочная звонница с круглой водной чашей и юным духом; L2 — широкая двухскатная звонница с флагами, двумя каменными водостоками и хранителем в мантии с полумесяцем и двойной водяной лентой; L3 — ступенчатое святилище с водопадами, подвесными бирюзовыми фонарями, высоким гребнем двойной приливной волны с золотой эмблемой и старшим хранителем с волновым венцом и аквамариновым ореолом.
- **Слоистые ассеты и повторяемость:** 3 исходных мастера сохранены без перекодирования в `ArtSource/InkAndLanterns/Masters/Tide{1..3}.jpg`. Скрипт `python3.12 ArtSource/InkAndLanterns/prepare_sprites.py` (Pillow 12.3.0) детерминированно извлекает 9 RGBA-спрайтов (`Tide{1..3}{Shrine,Bell,Spirit}.png`) с чистыми альфа-краями и внутренними просветами; `--check` подтверждает побайтное совпадение всех 21 спрайта `InkAndLanterns` без изменения прежних 12 спрайтов FLAME/Shade/Warden.
- **Анимация и игровой контракт:** `InkTideView` независимо качает колокол (маятник вокруг верхнего pivot `0.90`, период `3.2 s`) и духа (`2.6 s`) на общем presentation clock (`activeDelta`). Реальный `AttackEvent` через `FlameModelBinding.ReactToShot` разворачивает духа к цели, запускает короткий выпад-удар (`0.28 s`) и затухающую раскачку колокола (`0.42 s`), а существующий `BasicProjectilePool` выпускает прежнюю движущуюся водную каплю из `InkTideView.Muzzle` с наложением `Wet` и сохранённой захваченной целью. Pause полностью замораживает обе части и часы, `Time.timeScale = 2` ускоряет их, Resume продолжает без скачка.
- **Интеграция и границы:** `BattleSceneController` привязывает опциональный `inkTideLevels[3]`, `FlameModelBinding` узко расширен для `tide` с сохранением прежнего `tideLevels` (ART3 FBX) и graybox fallback в не-Ink fixtures. Preview L1 и построенная TIDE L1 используют один production prefab `Tide1.prefab` и общее основание `InkFlameFoundation.asset` на `BuildCellOverlay.IslandSurfaceY = -0.065`. Все 18 башен проходят grounded foundation / projected cell проверку PR #108. Upgrade L1→L2→L3, Sell, Continue, Combat rollback, New Game и выгрузка не оставляют старых моделей, копий материалов и активных binding. Детерминированные production replay traces FLAME и GALE (`Art406`) побайтно совпали с baseline.
- **Проверки и качество:**
  - `./Scripts/run-static-checks.sh` — **38/38 OK**, Static Unity checks PASS (`version`, `packages`, `.meta`, `GUID`, `Assembly Definitions`). [Static](reports/static.txt)
  - `git diff --check` — PASS.
  - `unity command script recompile` / `recompile_status` — 0 ошибок. [Compile](reports/compile.json)
  - Двойная повторная генерация `InkBattleArtBuilder.ImportAndBindTide()` (`RebuildCheck.cs`) — `stable: true`, `unityReserialized: []`, 17 файлов (`Battle.unity`, `Tide1..3.prefab`, все `.meta`) побайтно стабильны; `ValidateSavedBattle()` и `ValidateSavedMainMenu()` — 0 ошибок. [Roundtrip](reports/roundtrip.json)
  - Полный unfiltered **EditMode**: **1330/1330 Passed** (0 Failed, 0 Skipped, 0 Inconclusive, 1330 уникальных). [EditMode](reports/EditMode.json) · [Restored](reports/edit-restored.tsv)
  - Полный unfiltered **PlayMode**: **114/114 Passed** (0 Failed, 0 Skipped, 0 Inconclusive, 114 уникальных). [PlayMode](reports/PlayMode.json)
- **Окружение и local carry-in:** Unity `6000.3.28f1`, macOS arm64, Metal, `iOS` target, Quality `Mobile`, `Linear`. Четыре локальных carry-in файла (`Assets/Settings/Mobile_RPAsset.asset`, `GrayboxSelection.mat`, `GrayboxTower.mat`, `GrayboxTowerPreview.mat`) сохранены побайтно с исходными SHA-256 и не входят в PR. [Render inputs](reports/render-inputs.json) · [Manifest](manifest.json)

## Бюджет рендеринга и памяти (Before / After)

| Метрика (на 1 башню TIDE) | Before (ART3 3D FBX) | After (ART.REWORK.1a Ink TIDE) |
| --- | --- | --- |
| Meshes / Renderers | 2 MeshFilter / 2 MeshRenderer (body + stencil mask) | 1 MeshFilter + 1 MeshRenderer (`InkFlameFoundation.asset`, shared) + 3 SpriteRenderer |
| Треугольники (L1 / L2 / L3) | 2 712 / 4 168 / 4 616 (вкл. stencil pass) | 44 / 44 / 44 (38 основание + 6 спрайты) |
| Материалы / слоты | 3 слота (`MAT_Art1_Surface`, `MAT_Art1_Glow`, `MAT_Art21_TowerMask`) | 2 общих (`MAT_Art1_Surface`, `Shrine.mat`), 0 новых материалов и шейдеров |
| Проходы stencil 64 | Отдельный дублирующий MeshRenderer pass | Встроено в 1 pass `Shrine.mat` (`_DepthWrite=1`, `_StencilWriteMask=64`, `_Cutoff=0.40`) |
| Runtime material clones | 0 | 0 |
| Managed allocations (`1000 idle` / `1000 shot`) | n/a (статичная модель) | **0 B / 0 B** ([Замер](fixture/events.tsv)) |

### Новые текстуры TIDE (9 RGBA PNG, trilinear, mipmaps + `mipMapsPreserveCoverage`, `isReadable = false`, iOS ASTC 6×6)

| Спрайт | Размер | Pivot (x, y) | Editor RGBA32 + mips | iOS ASTC 6×6 + mips (upper bound) |
| --- | --- | --- | --- | --- |
| `Tide1Shrine.png` | 315×384 | (0.50, 0.03) | 644 236 B | 72 688 B |
| `Tide1Bell.png` | 188×256 | (0.50, 0.90) | 256 524 B | 29 616 B |
| `Tide1Spirit.png` | 248×384 | (0.50, 0.05) | 507 784 B | 57 648 B |
| `Tide2Shrine.png` | 345×384 | (0.50, 0.03) | 705 940 B | 79 472 B |
| `Tide2Bell.png` | 180×256 | (0.50, 0.90) | 245 644 B | 27 888 B |
| `Tide2Spirit.png` | 293×384 | (0.50, 0.05) | 599 404 B | 67 376 B |
| `Tide3Shrine.png` | 356×384 | (0.50, 0.03) | 728 932 B | 82 032 B |
| `Tide3Bell.png` | 135×256 | (0.50, 0.90) | 183 724 B | 21 568 B |
| `Tide3Spirit.png` | 239×384 | (0.50, 0.05) | 488 488 B | 54 704 B |
| **Итого (9 спрайтов)** | ≤ 356×384 | — | **4 360 676 B (4.16 MiB)** | **492 992 B (481.4 KiB)** |

> Примечание: это расчёт декодированного объёма по форматам и счётчики Editor; они не являются замером native iPhone performance/memory.

## GameView PNG и непрерывное Play Mode видео

### Непрерывное Play Mode видео

- [play/gameview.mp4](play/gameview.mp4) — H.264, `1600×900`, `13.133 s`, `197` кадров, полное декодирование FFmpeg PASS ([метаданные](reports/video.json), [покадровый журнал](play/events.tsv)). Показывает на реальной production-сцене Battle: спокойный idle TIDE L1 (независимая раскачка колокола и духа) рядом с FLAME → Upgrade L1 → L2 → L3 → реальный бой с вылетом капли TIDE из колокола, попаданием и Wet → Pause (полная заморозка tick и анимаций) → Resume (продолжение без скачка). Использует явно обозначенный all-open/high-gold fixture на production Battle/камере/UI для демонстрации всех трёх уровней в одном непрерывном ролике.

### Earned flow (штатный New Game → волны 1–3 → открытие TIDE → волна 4)

Штатная сессия от `MainMenu → New Game` (150 gold, старт FLAME, волны 1–3, выбор `tide` после волны 3, 100 заработанного золота в подготовке волны 4; улучшение L2 оплачено законной продажей двух заработанных башен FLAME без инъекции ресурсов). [Журнал](earned/events.tsv)

| Состояние | Полный GameView PNG |
| --- | --- |
| Preview TIDE L1 + контекстные метки и дальность | [earned/01-tide-preview.png](earned/01-tide-preview.png) |
| Построенная TIDE L1 рядом с FLAME и карточка | [earned/02-tide-built-l1.png](earned/02-tide-built-l1.png) |
| Бой: вылет капли TIDE из колокола + реакция Steam/Wet | [earned/03-tide-shot-wet.png](earned/03-tide-shot-wet.png) |
| Улучшенная заработанная TIDE L2 после Continue | [earned/04-tide-upgrade-l2.png](earned/04-tide-upgrade-l2.png) |
| После Sell и повторного Continue (чистая карта) | [earned/05-tide-sell-continue.png](earned/05-tide-sell-continue.png) |

### Постановочный fixture (явно обозначен: all-open / 20 000 gold на production Battle)

Не выдаётся за earned flow; используется для одновременного показа L1–L3 рядом с FLAME, плотного боя со Стражем Разрыва и 4 профилей экрана. [Журнал fixture](fixture/events.tsv) · [Журнал profiles](profiles/events.tsv)

| Состояние | Полный GameView PNG |
| --- | --- |
| TIDE L1/L2/L3 рядом с FLAME L1/L2/L3 (верх/центр/низ поля) | [fixture/01-tide-l1-l2-l3-and-flame.png](fixture/01-tide-l1-l2-l3-and-flame.png) |
| Выделенные уровни (footprint + карточка) | [L1](fixture/02-tide-l1-selected.png) · [L2](fixture/03-tide-l2-selected.png) · [L3](fixture/04-tide-l3-selected.png) |
| Выстрел TIDE / попадание / Wet | [fixture/05-tide-shot-impact-wet.png](fixture/05-tide-shot-impact-wet.png) |
| Плотный бой (волна 8): Shade + Страж, HP, 2 значка статусов, перекрытия | [fixture/06-dense-combat-occlusion-boss.png](fixture/06-dense-combat-occlusion-boss.png) |

| Профиль экрана | Safe area | Полный GameView PNG |
| --- | --- | --- |
| Baseline `1600×900` | `(0, 0, 1600, 900)` | [profiles/baseline-1600x900.png](profiles/baseline-1600x900.png) |
| Narrow `1136×640`, DPR 2 | `(0, 0, 1136, 640)` | [profiles/narrow-1136x640.png](profiles/narrow-1136x640.png) |
| Modern `2556×1179`, DPR 3 | inset 132 / 63 | [profiles/modern-2556x1179.png](profiles/modern-2556x1179.png) |
| iPad `2048×1536`, DPR 2 | inset 0 / 40 | [profiles/ipad-2048x1536.png](profiles/ipad-2048x1536.png) |

На всех четырёх профилях L1/L2/L3 различимы по крупным формам, основания сидят в клетках, путь и карточка читаемы без изменения компоновки UI.

## Команды воспроизведения

- Спрайты из мастеров: `python3.12 ArtSource/InkAndLanterns/prepare_sprites.py --check`
- Статика и diff: `./Scripts/run-static-checks.sh` и `git diff --check`
- Импорт и roundtrip в Unity Editor: `Veilward.Editor.InkBattleArtBuilder.ImportAndBindTide()` и `unity command script eval -- --file Docs/review/ART.REWORK.1a/tools/RebuildCheck.cs`
- Полный EditMode: `run_edit_with_snapshots.py` (обёртка с `RESULT_DIR=TestResults/ART109`, `unity command test run -- --mode editor`)
- Полный PlayMode: `./Scripts/run-play-mode-tests.sh`
- Read-only проверка поставки без запуска Unity: `./Docs/review/ART.REWORK.1a/verify_delivery.py --decode-video` (с `--require-capture-inputs` проверяет наличие точных 4 локальных carry-in файлов со съёмки).

## NOT VERIFIED / BLOCKED

- Физические iPhone / iPad, реальный touch/safe area на железе, native GPU/memory/thermal profiling: **Deferred to prerelease QA #53/#54/#55**.
- Независимое техническое/визуальное review и подтверждение владельца по PR и правам на AI-generated мастера ожидаются; self-merge и релиз не выполнялись.
- Остальные семейства (`GALE`, `STONE`, `STEAM`, `STORM`) и музыка (`#49`) вне scope данного PR.
