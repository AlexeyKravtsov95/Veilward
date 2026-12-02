# Provenance и источники — ART.REWORK.2a (#129)

Настоящая запись оформлена в соответствии с `Docs/ART_PIPELINE.md` («Происхождение и лицензии»).

> **Важно:** Все изображения в `ArtSource/References/ART_REWORK_2/` и `Docs/review/ART.REWORK.2a/concepts/` являются **визуальными концепт-макетами (concept mockups)** для выбора художественного направления владельцем. Они **не являются** готовыми production-ассетами Unity и **не выдаются** за фактический Unity GameView. Наличие AI-генерации не является доказательством авторских прав или допустимости коммерческого использования; окончательное художественное и правовое одобрение остаётся за владельцем проекта.

## 1. Входные материалы (собственные / принятые проектом)

| Файл | Назначение | Происхождение |
| --- | --- | --- |
| `ArtSource/References/ART_REWORK_0/ink-and-lanterns-concept.png` | Утверждённый стилевой референс направления B («Чернила и фонари») | Принят владельцем в `#100` (git blob `bca4ed2d46e325b65a7ee9f580322ee4da2a269b`) |
| `Assets/_Game/Art/Sprites/InkAndLanterns/*.png` | Реальные production-спрайты 6 семейств башен, Shade и Rift Warden | Поставлены в `ART.REWORK.0a` и `ART.REWORK.1a–1e` (`#100`, `#109`, `#111`, `#113`, `#115`, `#117`) |
| `Docs/review/ART.REWORK.2a/baseline/01..07-*.png` | Фактические кадры production `Battle.unity` (`1600×720`, `1600×900`, `1136×640`, `2048×1536`, Prep и Combat) и элементы реального HUD | Сняты в Unity Editor `6000.3.28f1` (`Quality = Mobile`, `Assets/Settings/Mobile_RPAsset.asset`) |
| `ArtSource/References/ART_REWORK_2/blueprint_concept_a_1600x720.png` | Точная геометрическая схема сетки 12×8, пути и эндпоинтов для камеры A | Сгенерирована детерминированным Python-скриптом из математической проекции `EightWaveAbilityBossV2` |
| `ArtSource/References/ART_REWORK_2/blueprint_concept_b_1600x720.png` | Точная геометрическая схема сетки 12×8, пути и эндпоинтов для камеры B | Сгенерирована детерминированным Python-скриптом из математической проекции `EightWaveAbilityBossV2` |

## 2. AI-сгенерированные концепт-мастера (окружение и Heart of the Seal)

- **Инструмент / сервис:** встроенный инструмент генерации изображений (`image-generator` / `generate_image`).
- **Модель, версия, seed / job ID:** инструментом не раскрыты.
- **Дата генерации:** `2026-12-02`.
- **Формат:** JPEG `1376×768` (максимальный поддерживаемый инструментом широкоформатный аспект `16:9`; без перекодирования исходных файлов).
- **Ручная дорисовка исходников:** не выполнялась. Последующая сборка боевых/подготовительных сцен с реальными игровыми спрайтами, контекстными метками, HUD и 1:1 кропами полностью автоматизирована в `compose_concepts.py`.

### Зафиксированные SHA-256

| Файл | Размер | SHA-256 |
| --- | --- | --- |
| `blueprint_concept_a_1600x720.png` | `1600×720` | `7e367f6f7472f88e51933c96e021f107bd39c42c402b7013e31a929b22dab4bd` |
| `blueprint_concept_b_1600x720.png` | `1600×720` | `49567d2b05c0160a3c2b955281f4d24e7ddb51ed177207dcd9128c83144564d2` |
| `concept_a_environment_master.jpg` | `1376×768` | `299d97433e653432ee0a8a392badd15135d9c572b7fa9f4a9ea78d059400d40b` |
| `concept_b_environment_master.jpg` | `1376×768` | `29faf1b85fa8c650c97b7ea36c77a7e3e321e97cbc37f7b3a7f6bc69336f794c` |
| `heart_of_the_seal_master.jpg` | `1376×768` | `2f8483d1b77129944bb48941ef82a61a8429a2ab9055b2e6f9e93f68f41e95ef` |
| `heart_silhouette_mask_a.png` *(генерируется детерминированно `compose_concepts.py`)* | `1376×768` | `e73a383a7e0278a9df5905a9f7ea1f35021f4ad9ac7e7aec0ff856a7aa346e52` |
| `heart_silhouette_mask_b.png` *(генерируется детерминированно `compose_concepts.py`)* | `1376×768` | `a8b00202455657e81e422f92a9dc077e2b4f0ad507eee94b6fbb834db04fd3ea` |

### Точные промпты генерации

#### 2.1. `concept_a_environment_master.jpg` (Вариант A — широкая 3/4 диорама)

- **Входы:** `ink-and-lanterns-concept.png` (стиль), `blueprint_concept_a_1600x720.png` (геометрия).
- **Промпт:**
  > Wide landscape hand-painted 2.5D game battlefield environment concept art for VEILWARD ("Ink and Lanterns" Style B) matching ink-and-lanterns-concept.png style and blueprint_concept_a_1600x720.png exact island silhouette and S-shaped path geometry. Wide sweeping hand-painted terraced floating sanctuary island; calm matte jade-moss grass plateau (no clutter, no grid lines); sculpted slate-and-moss cliffs with two gentle cascading waterfalls into clouds below; subtle coral-blossom branches and small warm stone lanterns only on far outer corners; weathered warm-sandstone and muted slate-ochre flagstone S-path with dark-ink curbs and tiny bend post-lanterns; lower-left ornate dark-indigo and vermilion wooden Torii Shrine Gate with shide and amber lanterns; upper-right Heart of the Seal (stepped octagonal dark-slate and antique-bronze dais integrated into path end, hovering faceted warm-gold and jade-cyan Seal Crystal encircled by a tilted glowing golden runic seal ring and four corner ward-pillars; not a tower, not a torii gate, not a pot); low-contrast twilight indigo/jade mountain archipelago backdrop with distant floating pagoda silhouette and muted pale moon in upper-right sky and cloud banks below. Zero towers, zero spirits/enemies, zero UI/text/markers.

#### 2.2. `concept_b_environment_master.jpg` (Вариант B — тактическая 2.5D-изометрия)

- **Входы:** `ink-and-lanterns-concept.png` (стиль), `blueprint_concept_b_1600x720.png` (геометрия).
- **Промпт:**
  > Wide landscape hand-painted 2.5D isometric game battlefield environment concept art for VEILWARD ("Ink and Lanterns" Style B) matching ink-and-lanterns-concept.png style and blueprint_concept_b_1600x720.png exact diamond isometric rotation and zig-zag S-path geometry. Sculpted diamond-angled terraced stone-fortress floating island with beveled dark-indigo basalt cliffs, stepped stone retaining walls, calm matte jade-slate courtyard plateau (no clutter, no grid lines), restrained dwarf jade pines and bronze braziers only on far outer corners; recessed carved-slate and warm-ochre ritual flagstone pathway with dark-ink joints and bronze trim; mid-left dark-indigo stone and bronze Rift Torii Archway with subtle coral rift wisps and paper talismans; mid-right grounded Runic Astrolabe Seal Altar (Heart of the Seal) embedded cleanly into path terminus with concentric glowing jade-gold runes and faceted golden-jade lotus-crystal core suspended inside twin curved antique-bronze seal-arcs; ultra-clean minimalist layered indigo-jade cloud sea backdrop with very faint mist-veiled distant monolith peaks (no moon, no busy buildings). Zero towers, zero spirits/enemies, zero UI/text/markers.

#### 2.3. `heart_of_the_seal_master.jpg` (Лист состояний Heart of the Seal)

- **Вход:** `ink-and-lanterns-concept.png` (стиль).
- **Промпт:**
  > High-resolution 16:9 hand-painted "Ink and Lanterns" (Style B) 2x2 concept design sheet on warm textured cream parchment with thin dark-ink dividers and zero text/letters/UI/characters, orthographic 3/4 view (~38 degrees), showing two Heart of the Seal architectural shrine variants in normal state vs enemy-leak / HP-loss cue state: Top-Left Floating Crystal Seal Sanctum (normal serene jade-gold glow), Top-Right Floating Crystal Seal Sanctum (enemy leak cue: coral-crimson crystal fractures, splintered vermilion runic ring, shockwave, purple-indigo void wisps), Bottom-Left Runic Astrolabe Seal Altar (normal luminous jade-gold floor runes and lotus-crystal in twin bronze arcs), Bottom-Right Runic Astrolabe Seal Altar (enemy leak cue: pulsing coral-red runes and arcs, fractured coral-amber impact flash, shattered shock ring, void smoke tendrils).

## 3. Воспроизводимая сборка композитов и аудит проекции

- **Скрипт:** `ArtSource/References/ART_REWORK_2/compose_concepts.py`
- **Команда воспроизведения:** `python3.12 ArtSource/References/ART_REWORK_2/compose_concepts.py`
- **Зависимости:** Python 3.12 + Pillow `12.3.0` (стандартный стек проекта из `ArtSource/InkAndLanterns/prepare_sprites.py`).
- **Единая модель, production HUD и аудит фактического силуэта (Revision 3):** `CAMERA_MODELS` внутри `compose_concepts.py` является единственным источником ортографических параметров камеры для `camera-comparison.json`, `projection-and-overlap-audit.json` и всех 13 PNG-артефактов (включая `1600×720` и `1600×900` в `Preparation` и `Dense Combat` для A и B, размеченный контрольный кадр `concept-a-1600x900-prep-heart-audit.png`, лист Heart of the Seal, сравнительный лист и 1:1 native crops). Аудит перекрытий использует точную геометрию production HUD (`Battle.unity` + `BattlePlayerUiBuilder.cs` `CanvasScaler 740×400 Expand`, `BattleHudSafeArea.cs` и `BattlePlacementController.cs` `DockBuildDrawer` bottom/top + `UpdateBuildDrawerFit`). Воспроизводимые бинарные маски видимого силуэта Сердца Печати (`heart_silhouette_mask_a.png`, `heart_silhouette_mask_b.png`) строятся детерминированно и преобразуются тем же similarity-преобразованием `(sf, x0, y0)`, что и AI-мастера при сборке макетов. Масштаб спрайтов строго равен `camera_px_per_unit × 1.05`, погрешности проекции (`RMS / max px`) и проверки HUD/дороги/соседних клеток экспортируются в JSON, а каждый макет содержит явную маркировку `CONCEPT A/B MOCKUP · NOT GameView`.
