# ART.REWORK.2b — Validation & Evidence (Hybrid A + Calm Background B)

- **Branch:** `art-rework2b-battlefield-hybrid` ([PR #131](https://github.com/AlexeyKravtsov95/Veilward/pull/131))
- **Base:** `origin/main` (`9cde1e5`, PR #130)
- **Specification:** [Docs/ART_REWORK_2B_BATTLEFIELD.md](../../ART_REWORK_2B_BATTLEFIELD.md) · [Docs/ART_REWORK_2A_BATTLEFIELD_CONCEPT.md](../../ART_REWORK_2A_BATTLEFIELD_CONCEPT.md)
- **Regression contract:** `AR2B-01`…`AR2B-10` in [Docs/REGRESSION.md](../../REGRESSION.md)
- **Unity:** `6000.3.28f1`, URP `17.3.0`, Quality `Mobile` (`Mobile_RPAsset.asset`), 0 новых packages, 0 новых Render Features.

---

## 1. Видео из Unity, нативные кадры GameView и крупные планы

- **Короткое видео из Unity (`1280×576`, `20 fps`, `7.0 с`, H.264, `175.5 КБ`):** [opening-wave1-portal.mp4](opening-wave1-portal.mp4) — показывает однократную реплику лиса в подготовке 1-й волны после `New Game` → запуск 1-й волны и скрытие реплики → вспышку дымчато-фиолетового портала Разлома (с разрушенной аркой в глубине завесы) и проявление силуэта Тени → проход первых Теней через каменный порог с перекрытием ближней стойкой торий прямо на середину каменной кладки дороги.

Все кадры в `frames/` сняты после переключения окна Unity `GameView` на нативный `FixedResolution` целевого профиля (`Camera.main.pixelWidth × pixelHeight` и `Camera.main.aspect` проверены перед каждым захватом):
- `1600×720` (20:9): `aspect = 2.2222`, `orthoSize = 5.450`, `heartX = 71.41%`, **запас нижнего края скалы острова `+27.3 px`** (остров целиком в кадре, 0 обрезки, 0 светлого среза под правым водопадом).
- `1600×900` (16:9): `aspect = 1.7778`, `orthoSize = 5.450`, `heartX = 76.77%`, **запас нижнего края скалы острова `+34.1 px`**.
- `1136×640`: `aspect = 1.7750`, `orthoSize = 5.450`, `heartX = 76.81%`, нижний запас скалы `+24.2 px`.
- `2560×1600` (16:10): `aspect = 1.6000`, `orthoSize = 5.620`, `heartX = 78.84%`, нижний запас скалы `+83.0 px`.
- `2048×1536` (4:3): `aspect = 1.3333`, `orthoSize = 6.744`, `heartX = 78.84%`, нижний запас скалы `+194.4 px`.

| Состояние (`1600×720` нативный 20:9, одинаковая камера) | Предыдущая ревизия PR #131 (`before-polish/`) | Актуальная версия PR #131 (`frames/`) |
|---|---|---|
| **Пустое поле `1600×720` (целый необрезанный остров)** — нижний силуэт скалы целиком читается (включая участок под правым водопадом), облачный слой перенесён за скалу | [01-current-1600x720-empty.png](before-polish/01-current-1600x720-empty.png) | [00-after-1600x720-empty.png](frames/00-after-1600x720-empty.png) |
| **Пустое поле `1600×900` (целый необрезанный остров)** | — | [00-after-1600x900-empty.png](frames/00-after-1600x900-empty.png) |
| **Реплика лиса перед 1-й волной (`New Game`)** — компактный неблокирующий баннер в верхнем левом небе с точным текстом | — | [00a-after-1600x720-fox-opening.png](frames/00a-after-1600x720-fox-opening.png) |
| **Выход первой Тени из портала торий (игровая камера `1600×720`)** — вспышка фиолетовой завесы, выход строго на середину дороги | — | [00b-after-1600x720-wave-start-torii.png](frames/00b-after-1600x720-wave-start-torii.png) |
| **Крупный план торий и порога (`1200×900`)** — обе стойки по центру пьедесталов порога, фиолетовая завеса и силуэт Тени, перекрытие ближней стойкой без stencil-просвета | — | [00c-torii-threshold-closeup.png](frames/00c-torii-threshold-closeup.png) |
| **Крупный план обоих поворотов кладки (`1200×900`)** — светлые плиты разной длины со швами вразбежку, аккуратный симметричный бордюр, короткие контактные тени без тёмного ореола и растянутых полос | — | [00d-road-bends-closeup.png](frames/00d-road-bends-closeup.png) |
| **Крупный план остатков старого моста и портала (`1200×900`)** — каменный подход к обломанному устою у обрыва, объёмные обломки за сеткой и силуэт разрушенной арки в глубине завесы | — | [00e-west-bridge-torii-closeup.png](frames/00e-west-bridge-torii-closeup.png) |
| **Постройка башни на клетке `(-6,-2)` (`1200×900`)** — клетка за воротами на подходе моста полностью доступна для выбора и застройки | — | [00f-west-bridge-cell-minus6-minus2-tower.png](frames/00f-west-bridge-cell-minus6-minus2-tower.png) |
| **Стык каменной кладки со ступенями Сердца (`1200×900`)** — совпадение тона песчаника и ширины однорядного бордюра | — | [00g-heart-stairs-join-closeup.png](frames/00g-heart-stairs-join-closeup.png) |
| **Строительство** (6 семейств L3, выбор `(4,3)` у Сердца Печати, панель строительства, спокойная читаемая площадка) | [02-current-1600x720-building.png](before-polish/02-current-1600x720-building.png) | [01-after-1600x720-prep-6families.png](frames/01-after-1600x720-prep-6families.png) |
| **Плотный бой с боссом** (Волна 8: все 6 L3 + `Shade` + `Rift Warden`, выходящий из портала, Boss HUD, читаемая дорога) | [03-current-1600x720-boss-dense.png](before-polish/03-current-1600x720-boss-dense.png) | [03-after-1600x720-boss-dense.png](frames/03-after-1600x720-boss-dense.png) |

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

| Профиль | Insets (L/R/B/T px) | `orthoSize` | Консерв. bbox-зазор idle / leak (треб. `≥ 15 px`) | Прямой PNG-зазор в нативном кадре | Запас нижнего края скалы (px) |
|---|---:|---:|---:|---:|---:|
| **`1600×720` (нативный 20:9)** | `0/0/0/0` | `5.450` | **`+31.0 / +31.5 px`** | **`+52 px`** (`swBot=108`, `heartTop=160`) | **`+27.3`** |
| `1600×720` Spark 40 Left / Right | `80/0/48/0` · `0/80/48/0` | `5.450` | **`+31.0 / +31.5 px`** | — | `+27.3` |
| **`1600×900` (нативный 16:9)** | `0/0/0/0` | `5.450` | **`+44.7 / +45.4 px`** | **`+73 px`** (`swBot=129`, `heartTop=202`) | **`+34.1`** |
| `1600×900` Narrow + 3-btn | `70/120/0/0` | `5.450` | **`+44.7 / +45.4 px`** | — | `+34.1` |
| `1136×640` (нативный) | `0/0/0/0` | `5.450` | **`+32.0 / +32.4 px`** | **`+51 px`** (`swBot=92`, `heartTop=143`) | `+24.2` |
| `2560×1600` | `0/0/0/0` | `5.620` | **`+119.6 / +120.7 px`** | **`+160 px`** (`swBot=208`, `heartTop=368`) | `+83.0` |
| **`2560×1600` Tablet Bars** | **`0/0/96/48`** | **`5.620`** | **`+71.6 / +72.7 px`** | **`+112 px`** (с учётом `48 px` top bar) | **`+83.0`** |
| `2048×1536` (нативный 4:3) | `0/0/0/0` | `6.744` | **`+223.7 / +224.6 px`** | **`+256 px`** (`swBot=166`, `heartTop=422`) | `+194.4` |
| `2048×1536` iPad Home | `0/0/40/0` | `6.744` | **`+223.7 / +224.6 px`** | — | `+194.4` |

---

## 3. Результаты проверок (VERIFIED)

- **Static checks:** `./Scripts/run-static-checks.sh` — **PASS** (`38/38` unittest + `Static Unity checks: PASS (version, packages, .meta, GUID, Assembly Definitions)`).
- **Git whitespace/conflict check:** `git diff --check` — **PASS** (exit 0, 0 предупреждений).
- **EditMode suite:** `./Scripts/run-edit-mode-tests.sh` — **1394 / 1394 PASS** (`Failed: 0`, `Skipped: 0`, `Inconclusive: 0`), включая `BattlefieldHybridEditModeTests` (`AR2B-01`…`AR2B-10`: зазор `≥ 15 px` в `idle` и `leak` на всех 10 профилях, выравнивание и глубина слоёв торий/портала `MAT_Battle_Torii`, полный необрезанный нижний силуэт скалы острова в `1600×720` и `1600×900`, плоский подход `Western Bridge Causeway`, объёмные обломки моста строго за сеткой `x < -6.5` и доступность `(-6,-2)`).
- **PlayMode suite:** `./Scripts/run-play-mode-tests.sh` — **139 / 139 PASS** (`Failed: 0`, `Skipped: 0`, `Inconclusive: 0`), включая `BattlefieldHybridPlayModeTests` (`AR2B-02`…`AR2B-10`: реальный тап и строительство башни на `(-6,-2)` поверх подхода моста, `SpawnPortalView` старт волны / импульсы появления врагов / пауза / `Continue` / `New Game`, `OpeningFoxBannerController`, `SealHeartView`, плотный бой 8-й волны с `Shade` + `Rift Warden` + 6 L3).

---

## 4. Android APK для TECNO Spark 40

- **Команда сборки:** `python3 Scripts/export-android.py --version 0.1.0 --version-code 3`
- **Файл (gitignored, локальный артефакт):** `Builds/Android/0.1.0-3/veilward-0.1.0-vc3.apk`
- **Параметры:** `com.veilward.spiritdefense` · `versionName = 0.1.0` · `versionCode = 3` · `arm64-v8a` · `minSdk 29` · `targetSdk 36` · `screenOrientation = 11` (sensorLandscape)
- **Размер / состав:** `65 449 057` байт (`62.42 MiB`), `509` записей, `zipIntegrity = PASS`, `apksignerVerified = true` (`v2`)
- **SHA-256:** `4f2d01936a09299d724836d088c3e4ef8668967ba316a013c696f7eb620f62d0`
- **Исходный коммит сборки (`sourceSHA`):** `92de17e36d2625610b52c66fe3a2a697c8f904fd`
- **Установка на устройство:** `adb install -r Builds/Android/0.1.0-3/veilward-0.1.0-vc3.apk`
- **Drift после сборки:** 5 подтверждённых serialization-only файлов из `Builds/Android/0.1.0-3/tracked-drift.json` возвращены через `git checkout --`, рабочее дерево чистое.

---

## 5. NOT VERIFIED / BLOCKED

- **Физический телефон TECNO Spark 40 (`AND1-08` / ручная проверка APK на устройстве):** **NOT VERIFIED** — APK пересобрана и прошла локальный `aapt2`/`apksigner`/ZIP-аудит, но живой запуск и проверка на телефоне ожидают владельца.
- **Физический iPhone / Metal / TestFlight:** **NOT VERIFIED / BLOCKED** (Device Deferred QA `#53/#54/#55`).
- **Баланс (`BALANCE.1`):** намеренно не затрагивался; стартует отдельной задачей после приёмки игрового поля.
