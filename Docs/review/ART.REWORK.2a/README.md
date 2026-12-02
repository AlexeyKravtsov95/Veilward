# ART.REWORK.2a — Evidence, Baseline Audit & Concept Comparison (#129)

- **Задача:** Refs `#129`, `#33`, `#45`, `#44`, `#46`, `#100`, `#127`, `#126` (concept-only PR #130, Revision 2 после технического ревью; до выбора владельцем и до `ART.REWORK.2b` / `BALANCE.1 #126`).
- **Спецификация, аудит проекции/перекрытий и план реализации:** [Docs/ART_REWORK_2A_BATTLEFIELD_CONCEPT.md](../../ART_REWORK_2A_BATTLEFIELD_CONCEPT.md)
- **Редактируемые исходники, схемы, единый композитор и provenance:** [ArtSource/References/ART_REWORK_2/PROVENANCE.md](../../../ArtSource/References/ART_REWORK_2/PROVENANCE.md) · [compose_concepts.py](../../../ArtSource/References/ART_REWORK_2/compose_concepts.py)
- **База:** `origin/main` `27ba734` (после merge PR #128 / `cfacd32`).
- **Дата:** `2026-12-02`.

---

## 1. Обзорный Concept Sheet и 1:1 Native Readability Crops

> **Дисклеймер:** Все изображения концептов A/B и Heart of the Seal являются **концепт-макетами (AI-фон/остров + реальные production Ink-спрайты и реальный HUD)** для выбора направления владельцем. Они **не являются** фактическим Unity GameView и **не подтверждают** производительность на устройстве. Масштаб всех спрайтов в композитах строго равен `camera_px_per_unit × 1.05` из единой модели `CAMERA_MODELS` в `compose_concepts.py` и `camera-comparison.json`; погрешность подгонки нарисованного пути AI-мастера к идеальной ортографической решётке явно зафиксирована (`RMS 20.1 / 20.4 px` на `1600×720`, `25.1 / 25.5 px` на `1600×900`).

- **Сравнительный лист (Baseline vs Концепт A vs Концепт B, `1600×720`):**
  - [concepts/concept-sheet-comparison.png](concepts/concept-sheet-comparison.png)
- **1:1 Native Pixel Crops (100% нативные пиксели с `1600×720`, без зума):**
  - Башни (6 семейств), Shade и Rift Warden: [crops/crop-1to1-towers-and-enemies.png](crops/crop-1to1-towers-and-enemies.png)
  - Конечная точка маршрута — Heart of the Seal (было «горшок» vs A vs B): [crops/crop-1to1-endpoints-heart.png](crops/crop-1to1-endpoints-heart.png)
- **Heart of the Seal / Сердце Печати — нормальное состояние и сигнал при leak/потере HP:**
  - [concepts/heart-of-the-seal-states.png](concepts/heart-of-the-seal-states.png)

---

## 2. Полноэкранные концепты A и B (реальная геометрия 12×8 и реальный HUD)

Покрыты оба разрешения (`1600×720` 20:9 и `1600×900` 16:9) и оба режима (`Preparation` и `Dense Combat`) для обоих направлений (`hudHits = 0` во всех 8 кадрах):

| Сценарий | Концепт A — Широкая 3/4 диорама (**Рекомендуемый**, `ortho=5.45`, `×1.05`) | Концепт B — Тактическая 2.5D-изометрия (`ortho=6.40`, `×1.05`) |
| --- | --- | --- |
| `1600×720` (20:9 Android) · Preparation + `Placement Panel` + `BuildCellOverlay` | [concept-a-1600x720-prep.png](concepts/concept-a-1600x720-prep.png) | [concept-b-1600x720-prep.png](concepts/concept-b-1600x720-prep.png) |
| `1600×720` (20:9 Android) · Dense Combat (6 семейств + Shade + Rift Warden + Boss HUD) | [concept-a-1600x720-combat.png](concepts/concept-a-1600x720-combat.png) | [concept-b-1600x720-combat.png](concepts/concept-b-1600x720-combat.png) |
| `1600×900` (16:9 Landscape) · Preparation + `Placement Panel` + `BuildCellOverlay` | [concept-a-1600x900-prep.png](concepts/concept-a-1600x900-prep.png) | [concept-b-1600x900-prep.png](concepts/concept-b-1600x900-prep.png) |
| `1600×900` (16:9 Landscape) · Dense Combat (6 семейств + Shade + Rift Warden + Boss HUD) | [concept-a-1600x900-combat.png](concepts/concept-a-1600x900-combat.png) | [concept-b-1600x900-combat.png](concepts/concept-b-1600x900-combat.png) |

---

## 3. Baseline Production Battle (реальный Unity Editor Play Mode, `Mobile_RPAsset`)

Снято в активном Unity Editor `6000.3.28f1` на неизменённой production-сцене `Assets/_Game/Scenes/Battle.unity` с профилем **Quality `Mobile` (`Assets/Settings/Mobile_RPAsset.asset`)** и стандартной камерой `(8, 11, 8)`, `orthoSize = 8.5`. Для одновременного показа 6 семейств и волны 8 использован явный постановочный sandbox-fixture (без изменения сцены/конфигов).

| Состояние / профиль | Реальный Unity GameView PNG |
| --- | --- |
| `1600×720` (20:9 Android) · Preparation (6 семейств + `Placement Panel`) | [baseline/01-baseline-1600x720-prep-6families.png](baseline/01-baseline-1600x720-prep-6families.png) |
| `1600×720` (20:9 Android) · Combat (6 семейств + Shades на пути) | [baseline/02-baseline-1600x720-combat-shades.png](baseline/02-baseline-1600x720-combat-shades.png) |
| `1600×720` (20:9 Android) · Wave 8 Dense Combat + Rift Warden Boss + Boss HUD | [baseline/03-baseline-1600x720-boss-dense.png](baseline/03-baseline-1600x720-boss-dense.png) |
| `1600×900` (16:9) · Wave 8 Dense Combat + Rift Warden Boss | [baseline/04-baseline-1600x900-boss-dense.png](baseline/04-baseline-1600x900-boss-dense.png) |
| `1136×640` (Narrow compact) · Wave 8 Boss Combat | [baseline/05-baseline-1136x640-narrow.png](baseline/05-baseline-1136x640-narrow.png) |
| `2048×1536` (4:3 Tablet) · Wave 8 Boss Combat | [baseline/06-baseline-2048x1536-tablet.png](baseline/06-baseline-2048x1536-tablet.png) |
| `1600×900` (16:9) · Preparation (6 семейств + `Placement Panel`) | [baseline/07-baseline-1600x900-prep-6families.png](baseline/07-baseline-1600x900-prep-6families.png) |

- **JSON-замеры baseline, единая модель камер и полный аудит проекции/перекрытий:**
  - [baseline-metrics.json](baseline/baseline-metrics.json)
  - [camera-comparison.json](baseline/camera-comparison.json)
  - [projection-and-overlap-audit.json](baseline/projection-and-overlap-audit.json)
- **Сопоставимые Android 15 Emulator-кадры APK `0.1.0 vc2` (`sourceSHA 317e0080`):** [Pixel_9a Battle](../ANDROID.2/emulator-pixel9a-04-battle-built.png) · [Pixel_Tablet Battle + Placement](../ANDROID.2/emulator-tablet-03-battle-placement.png)

---

## 4. VERIFIED vs NOT VERIFIED / BLOCKED

### VERIFIED

- **Baseline geometry & pixel readback:** выполнены реальные измерения production `Battle.unity` и `EightWaveAbilityBossV2.asset` в Unity `6000.3.28f1` (`Mobile_RPAsset.asset`), подтверждены `96` клеток (`81` buildable / `15` blocked), `TotalLength = 14.0`, точные пиксельные размеры на 5 viewport-профилях и 7 реальных baseline GameView PNG.
- **Single camera model & visual-bbox overlap audit:** единая модель `CAMERA_MODELS` в `compose_concepts.py` напрямую формирует `camera-comparison.json`, `projection-and-overlap-audit.json` и все 12 PNG-артефактов; подтверждено `0%` перекрытия `Heart of the Seal`, `Rift Warden` (+HP/статусы) и `Shade` (+HP/статусы) с HUD на всех 5 профилях, зафиксированы погрешности подгонки AI-мастера (`RMS 20.1–25.5 px`), угловые L3-касания и вынос переднего ряда L3 относительно HP-бара `Shade`.
- **No runtime/scene/config changes:** ни один файл в `Assets/`, `ProjectSettings/`, `Packages/`, `Scripts/` не изменён.
- **Quality Gates (фактически запущенные на финальном состоянии ветки Revision 2):**

| Проверка | Команда | Результат | Статус |
| --- | --- | --- | --- |
| Static checks (self-tests + Unity version/packages/.meta/GUID/asmdef) | `./Scripts/run-static-checks.sh` | **38 / 38 OK** + **Static Unity checks: PASS** | **VERIFIED** |
| Diff & whitespace cleanliness | `git diff --check` | **PASS** (exit 0; 0 изменений в `Assets/`, `ProjectSettings/`, `Packages/`, `Scripts/`) | **VERIFIED** |
| Unified camera model, audit & compositor | `python3.12 ArtSource/References/ART_REWORK_2/compose_concepts.py` (`Pillow 12.3.0`) | **PASS** (exit 0; 12/12 PNG + `camera-comparison.json` + `projection-and-overlap-audit.json` воспроизведены; `hudHits = 0` во всех 8 макетах) | **VERIFIED** |
| Unity Editor Console (baseline `1600×900` Prep capture) | `unity command console get --since 145 --level error` | **0 new errors** (`compilationFailed: false`) | **VERIFIED** |
| Unity EditMode / PlayMode suites | — | **Не запускались** (concept-only PR без изменений Unity code/scenes/configs/assets) | **NOT RUN (concept-only)** |

### NOT VERIFIED / BLOCKED

- **Художественное одобрение и выбор A vs B:** ожидает решения владельца; оба направления сохранены, до ответа владельца реализация `ART.REWORK.2b` не начинается.
- **Правовая/коммерческая проверка AI-сгенерированных концепт-мастеров:** остаётся за владельцем проекта согласно `Docs/ART_PIPELINE.md`.
- **Unity EditMode / PlayMode test suites:** **не запускались повторно** в рамках этого concept-only PR, так как runtime/Editor/scene/config/asset-файлы Unity не изменялись (последний полный PASS на родительской базе PR #128 / `50c2fe1a`: EditMode `1371/1371`, PlayMode `134/134`; в данном PR это не выдаётся за новый прогон).
- **Physical Android device (TECNO Spark 40) / iPhone framing, touch & GPU performance:** не проверялись (`adb devices -l` пуст; концепт-макеты не являются GameView или device PASS и подлежат реальной проверке после реализации `ART.REWORK.2b` на APK `vc3` и устройстве).
