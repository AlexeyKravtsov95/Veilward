# ART.REWORK.2b — Validation & Evidence (Hybrid A + Calm Background B)

- **Branch:** `art-rework2b-battlefield-hybrid` ([PR #131](https://github.com/AlexeyKravtsov95/Veilward/pull/131))
- **Base:** `origin/main` (`9cde1e5`, PR #130)
- **Specification:** [Docs/ART_REWORK_2B_BATTLEFIELD.md](../../ART_REWORK_2B_BATTLEFIELD.md) · [Docs/ART_REWORK_2A_BATTLEFIELD_CONCEPT.md](../../ART_REWORK_2A_BATTLEFIELD_CONCEPT.md)
- **Regression contract:** `AR2B-01`…`AR2B-06` in [Docs/REGRESSION.md](../../REGRESSION.md)
- **Unity:** `6000.3.28f1`, URP `17.3.0`, Quality `Mobile` (`Mobile_RPAsset.asset`), 0 новых packages, 0 новых Render Features.

---

## 1. Нативные кадры GameView (без вертикального сжатия) и сравнение `1600×720` (20:9)

Все кадры в `frames/` сняты после переключения окна Unity `GameView` на нативный `FixedResolution` целевого профиля (`Camera.main.pixelWidth × pixelHeight` и `Camera.main.aspect` проверены перед каждым захватом):
- `1600×720` (20:9): `aspect = 2.2222`, `orthoSize = 5.450`, горизонтальный центр Сердца **`heartX = 71.41%`** ширины кадра.
- `1600×900` (16:9): `aspect = 1.7778`, `orthoSize = 5.450`, горизонтальный центр Сердца **`heartX = 76.77%`** ширины кадра (нативная более узкая горизонтальная композиция без растяжения/сжатия).
- `1136×640`: `aspect = 1.7750`, `orthoSize = 5.450`, **`heartX = 76.81%`**.
- `2560×1600` (16:10): `aspect = 1.6000`, `orthoSize = 5.620`, **`heartX = 78.84%`**.
- `2048×1536` (4:3): `aspect = 1.3333`, `orthoSize = 6.744`, **`heartX = 78.84%`**.

| Состояние (`1600×720` нативный 20:9, одинаковая камера) | Предыдущая ревизия PR #131 (`before-polish/`) | Пересобранная композиция A + B (`frames/`) |
|---|---|---|
| **Пустое поле** (асимметричные скальные террасы со встроенными чашами, каменный порог с подходом под тории, широкая дорога с бордюром и обочинами, 4 ступени к монументальному Сердцу) | [01-current-1600x720-empty.png](before-polish/01-current-1600x720-empty.png) | [00-after-1600x720-empty.png](frames/00-after-1600x720-empty.png) |
| **Начало волны — выход из-под торий** (`tick 7`: `Shade` выходят из-под арки через каменный порог прямо на середину дороги) | — | [00b-after-1600x720-wave-start-torii.png](frames/00b-after-1600x720-wave-start-torii.png) |
| **Строительство** (6 семейств L3, выбор `(4,3)` у Сердца Печати, панель строительства, спокойная читаемая площадка) | [02-current-1600x720-building.png](before-polish/02-current-1600x720-building.png) | [01-after-1600x720-prep-6families.png](frames/01-after-1600x720-prep-6families.png) |
| **Плотный бой с боссом** (Волна 8: все 6 L3 + `Rift Warden` со статусами и снарядами, Boss HUD, читаемая дорога) | [03-current-1600x720-boss-dense.png](before-polish/03-current-1600x720-boss-dense.png) | [03-after-1600x720-boss-dense.png](frames/03-after-1600x720-boss-dense.png) |

### Дополнительные нативные кадры (`Quality = Mobile`)

| Сценарий | Baseline (`ART.REWORK.2a`) | Нативный Hybrid A + B (`ART.REWORK.2b`) |
|---|---|---|
| Нижний ряд `(-4,-4)` на нативном `1600×720` + Spark 40 cutout/gesture (`80/0/48/0`) + верхняя панель строительства | — | [02-after-1600x720-prep-bottomrow-topdock.png](frames/02-after-1600x720-prep-bottomrow-topdock.png) |
| Прорыв врага на нативном `1600×720`: реальное падение `BaseHealth 20→19`, импульс Сердца (`0.55 с`) | — | [04-after-1600x720-heart-leak-pulse.png](frames/04-after-1600x720-heart-leak-pulse.png) |
| Нативный `1600×900` (16:9) Preparation (6 семейств L3, `(4,3)` выбран) | [07-baseline-1600x900-prep-6families.png](../ART.REWORK.2a/baseline/07-baseline-1600x900-prep-6families.png) | [05-after-1600x900-prep-6families.png](frames/05-after-1600x900-prep-6families.png) |
| Нативный `1600×900` (16:9) плотный бой: 6 L3 + `Shade` + `Rift Warden` + Boss HUD | [04-baseline-1600x900-boss-dense.png](../ART.REWORK.2a/baseline/04-baseline-1600x900-boss-dense.png) | [06-after-1600x900-boss-dense.png](frames/06-after-1600x900-boss-dense.png) |
| Нативный узкий `1136×640` Preparation | [05-baseline-1136x640-narrow.png](../ART.REWORK.2a/baseline/05-baseline-1136x640-narrow.png) | [07-after-1136x640-narrow.png](frames/07-after-1136x640-narrow.png) |
| Нативный планшет `2560×1600` с системными полосами `0/0/96/48` (`48 px` сверху) | — | [08-after-2560x1600-tablet-topbar.png](frames/08-after-2560x1600-tablet-topbar.png) |
| Нативный планшет `2048×1536` (`4:3`, адаптивный `orthoSize = 6.744`) | [06-baseline-2048x1536-tablet.png](../ART.REWORK.2a/baseline/06-baseline-2048x1536-tablet.png) | [09-after-2048x1536-tablet.png](frames/09-after-2048x1536-tablet.png) |

---

## 2. Замеры зазора `Start Wave ↔ Сердце` в нативных кадрах (`clearance-measurements.json`)

Камера без изменений: `position = (-2.2, 10.6, -13.6)`, `lookAt = (-0.5, 0.18, -0.15)`, `baseOrthoSize = 5.45`, `referenceMinAspect = 1.65` (`BattleCameraFraming`).
Полный JSON: [clearance-measurements.json](clearance-measurements.json).

В таблице приведены оба замера:
- **Консервативный bbox-зазор** (`RectTransform` кнопки `Start Wave` ↔ верхняя граница полного спрайт-прямоугольника Сердца в пиках `idle` / `leak`, проверяемый также в EditMode `BattlefieldHybridEditModeTests`).
- **Прямой пиксельный зазор по PNG** (от видимой нижней кромки красной кнопки `Start Wave` до видимой вершины кристалла Сердца прямо в сохранённом нативном кадре).

| Профиль | Insets (L/R/B/T px) | `orthoSize` | Консерв. bbox-зазор idle / leak (треб. `≥ 15 px`) | Прямой PNG-зазор в нативном кадре | Запас нижнего ряда `z=-4` до safe bottom (px) |
|---|---:|---:|---:|---:|---:|
| **`1600×720` (нативный 20:9)** | `0/0/0/0` | `5.450` | **`+31.0 / +31.5 px`** | **`+52 px`** (`swBot=108`, `heartTop=160`) | `+179.2` |
| `1600×720` Spark 40 Left / Right | `80/0/48/0` · `0/80/48/0` | `5.450` | **`+31.0 / +31.5 px`** | — | `+131.2` |
| `1600×900` (нативный 16:9) | `0/0/0/0` | `5.450` | **`+44.7 / +45.4 px`** | **`+73 px`** (`swBot=129`, `heartTop=202`) | `+223.9` |
| `1600×900` Narrow + 3-btn | `70/120/0/0` | `5.450` | **`+44.7 / +45.4 px`** | — | `+223.9` |
| `1136×640` (нативный) | `0/0/0/0` | `5.450` | **`+32.0 / +32.4 px`** | **`+51 px`** (`swBot=92`, `heartTop=143`) | `+159.2` |
| `2560×1600` | `0/0/0/0` | `5.620` | **`+119.6 / +120.7 px`** | **`+160 px`** (`swBot=208`, `heartTop=368`) | `+410.3` |
| **`2560×1600` Tablet Bars** | **`0/0/96/48`** | **`5.620`** | **`+71.6 / +72.7 px`** | **`+112 px`** (с учётом `48 px` top bar) | **`+314.3`** |
| `2048×1536` (нативный 4:3) | `0/0/0/0` | `6.744` | **`+223.7 / +224.6 px`** | **`+256 px`** (`swBot=166`, `heartTop=422`) | `+456.2` |
| `2048×1536` iPad Home | `0/0/40/0` | `6.744` | **`+223.7 / +224.6 px`** | — | `+416.2` |

---

## 3. Результаты проверок (VERIFIED)

- **Static checks:** `./Scripts/run-static-checks.sh` — **PASS** (`38/38` unittest + `Static Unity checks: PASS (version, packages, .meta, GUID, Assembly Definitions)`).
- **Android exporter unit tests:** `python3 -m unittest discover -s Scripts/tests -p "test_android_export.py"` — **12/12 PASS**.
- **Git whitespace/conflict check:** `git diff --check` — **PASS** (exit 0, 0 предупреждений).
- **EditMode suite:** `./Scripts/run-edit-mode-tests.sh` — **1390 / 1390 PASS** (`Failed: 0`, `Skipped: 0`, `Inconclusive: 0`), включая `BattlefieldHybridEditModeTests` (зазор `≥ 15 px` в обоих состояниях `idle` и `leak` на всех 10 профилях, компактный подиум `≤ 1.35 u`, `Art403` периферийный зазор и непрерывность пути `0..14 u`, 3-слойный фон B, `SealHeartView`, повторная генерация `BattleSceneBuilder.Build()`).
- **PlayMode suite:** `./Scripts/run-play-mode-tests.sh` — **137 / 137 PASS** (`Failed: 0`, `Skipped: 0`, `Inconclusive: 0`), включая `BattlefieldHybridPlayModeTests` (соседи Сердца `(4,3), (5,3), (4,1), (5,1)`, отклонение `(4,2)`/`(5,2)`, нижний ряд `z=-4` с `48 px` gesture inset и верхней панелью, реальный прорыв/пауза/`Continue`/`New Game`, плотный бой Волны 8 с `Shade` + `Rift Warden` + 6 L3) и `BattleEnvironmentPlayModeTests` (все 81 строительная и 15 заблокированных клеток).

---

## 4. Android APK для TECNO Spark 40

- **Команда сборки:** `python3 Scripts/export-android.py --version 0.1.0 --version-code 3`
- **Файл (gitignored, локальный артефакт):** `Builds/Android/0.1.0-3/veilward-0.1.0-vc3.apk`
- **Параметры:** `com.veilward.spiritdefense` · `versionName = 0.1.0` · `versionCode = 3` · `arm64-v8a` · `minSdk 29` · `targetSdk 36` · `screenOrientation = 11` (sensorLandscape)
- **Размер / состав:** `64 778 807` байт (`61.78 MiB`), `504` записей, `zipIntegrity = PASS`, `apksignerVerified = true` (`v2`)
- **SHA-256:** `8fab64e3fe3e2e2b7e5f4684b7c66a0302a2f310e5cb477e52c0b39f66204d4e`
- **Исходный коммит сборки (`sourceSHA`):** `21c2a4201b2c4de43b6c5f254b798ab284b57f69`
- **Установка на устройство:** `adb install -r Builds/Android/0.1.0-3/veilward-0.1.0-vc3.apk`
- **Drift после сборки:** 5 подтверждённых serialization-only файлов из `Builds/Android/0.1.0-3/tracked-drift.json` возвращены через `git checkout --`, рабочее дерево чистое.

---

## 5. NOT VERIFIED / BLOCKED

- **Физический телефон TECNO Spark 40 (`AND1-08` / ручная проверка APK на устройстве):** **NOT VERIFIED** — APK пересобрана и прошла локальный `aapt2`/`apksigner`/ZIP-аудит, но живой запуск и проверка на телефоне ожидают владельца.
- **Физический iPhone / Metal / TestFlight:** **NOT VERIFIED / BLOCKED** (Device Deferred QA `#53/#54/#55`).
- **Баланс (`BALANCE.1`):** намеренно не затрагивался; стартует отдельной задачей после приёмки игрового поля.
