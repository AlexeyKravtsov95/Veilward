# ART.REWORK.2b — Validation & Evidence (Hybrid A + Calm Background B)

- **Branch:** `art-rework2b-battlefield-hybrid`
- **Base:** `origin/main` (`9cde1e5`, PR #130)
- **Specification:** [Docs/ART_REWORK_2B_BATTLEFIELD.md](../../ART_REWORK_2B_BATTLEFIELD.md) · [Docs/ART_REWORK_2A_BATTLEFIELD_CONCEPT.md](../../ART_REWORK_2A_BATTLEFIELD_CONCEPT.md)
- **Regression contract:** `AR2B-01`…`AR2B-06` in [Docs/REGRESSION.md](../../REGRESSION.md)
- **Unity:** `6000.3.28f1`, URP `17.3.0`, Quality `Mobile` (`Mobile_RPAsset.asset`), 0 новых packages, 0 новых Render Features.

---

## 1. Before / After Real GameView Frames

| Сценарий | До (`ART.REWORK.2a` baseline) | После (`ART.REWORK.2b` Hybrid A + B) |
|---|---|---|
| Preparation `1600×720` (6 семейств L3, выбор `(4,3)` у Сердца) | [01-baseline-1600x720-prep-6families.png](../ART.REWORK.2a/baseline/01-baseline-1600x720-prep-6families.png) | [01-after-1600x720-prep-6families.png](frames/01-after-1600x720-prep-6families.png) |
| Preparation `1600×720` нижний ряд `(-4,-4)` + Spark 40 cutout/gesture (`80/0/48/0`) + верхняя панель строительства | — | [02-after-1600x720-prep-bottomrow-topdock.png](frames/02-after-1600x720-prep-bottomrow-topdock.png) |
| Плотный бой `1600×720`: все 6 L3 + `Shade` + `Rift Warden` + Boss HUD + статусы/HP/снаряды | [03-baseline-1600x720-boss-dense.png](../ART.REWORK.2a/baseline/03-baseline-1600x720-boss-dense.png) | [03-after-1600x720-boss-dense.png](frames/03-after-1600x720-boss-dense.png) |
| Прорыв врага `1600×720`: реальное падение `BaseHealth 20→19`, импульс Сердца Печати (`0.55 с`) | — | [04-after-1600x720-heart-leak-pulse.png](frames/04-after-1600x720-heart-leak-pulse.png) |
| Preparation `1600×900` (6 семейств L3, `(4,3)` выбран) | [07-baseline-1600x900-prep-6families.png](../ART.REWORK.2a/baseline/07-baseline-1600x900-prep-6families.png) | [05-after-1600x900-prep-6families.png](frames/05-after-1600x900-prep-6families.png) |
| Плотный бой `1600×900`: все 6 L3 + `Shade` + `Rift Warden` + Boss HUD | [04-baseline-1600x900-boss-dense.png](../ART.REWORK.2a/baseline/04-baseline-1600x900-boss-dense.png) | [06-after-1600x900-boss-dense.png](frames/06-after-1600x900-boss-dense.png) |
| Узкий `1136×640` Preparation | [05-baseline-1136x640-narrow.png](../ART.REWORK.2a/baseline/05-baseline-1136x640-narrow.png) | [07-after-1136x640-narrow.png](frames/07-after-1136x640-narrow.png) |
| Планшет `2560×1600` с системными полосами `0/0/96/48` (`48 px` сверху) | — | [08-after-2560x1600-tablet-topbar.png](frames/08-after-2560x1600-tablet-topbar.png) |
| Планшет `2048×1536` (`4:3`, адаптивный `orthoSize = 6.744`) | [06-baseline-2048x1536-tablet.png](../ART.REWORK.2a/baseline/06-baseline-2048x1536-tablet.png) | [09-after-2048x1536-tablet.png](frames/09-after-2048x1536-tablet.png) |

---

## 2. Замеры кадра и зазоров HUD (`clearance-measurements.json`)

Финальная камера в `Battle.unity` (без сдвига от базовой спецификации A — компактный силуэт Сердца Печати `1.34 u` шириной и `1.50 u` высотой дал требуемый запас `≥ 15 px` на всех 10 профилях при сохранении полного масштаба `+56%`):
- `position = (-2.2, 10.6, -13.6)`
- `lookAt = (-0.5, 0.18, -0.15)`
- `baseOrthoSize = 5.45`, `referenceMinAspect = 1.65` (`BattleCameraFraming`)

Полный JSON: [clearance-measurements.json](clearance-measurements.json).

| Профиль | Insets (L/R/B/T px) | `orthoSize` | `px / unit` | Нижний край `Start Wave` (px сверху) | Верхний край силуэта Сердца idle / leak (px сверху) | Зазор `Start Wave ↔ Сердце` idle / leak (треб. `≥ 15 px`) | Запас нижнего ряда `z=-4` до safe bottom (px) |
|---|---:|---:|---:|---:|---:|---:|---:|
| `1600×720` | `0/0/0/0` | `5.450` | `66.06` | `122.4` | `158.0 / 156.7` | **`+35.6 / +34.3 px`** | `+169.1` |
| `1600×720` Spark 40 Left | `80/0/48/0` | `5.450` | `66.06` | `122.4` | `158.0 / 156.7` | **`+35.6 / +34.3 px`** | `+121.1` |
| `1600×720` Spark 40 Right | `0/80/48/0` | `5.450` | `66.06` | `122.4` | `158.0 / 156.7` | **`+35.6 / +34.3 px`** | `+121.1` |
| `1600×900` | `0/0/0/0` | `5.450` | `82.57` | `147.0` | `197.6 / 195.8` | **`+50.5 / +48.8 px`** | `+211.3` |
| `1600×900` Narrow + 3-btn | `70/120/0/0` | `5.450` | `82.57` | `147.0` | `197.6 / 195.8` | **`+50.5 / +48.8 px`** | `+211.3` |
| `1136×640` | `0/0/0/0` | `5.450` | `58.72` | `104.4` | `140.5 / 139.3` | **`+36.1 / +34.9 px`** | `+150.3` |
| `2560×1600` | `0/0/0/0` | `5.620` | `142.34` | `235.2` | `364.8 / 361.8` | **`+129.6 / +126.6 px`** | `+388.5` |
| `2560×1600` Tablet Bars | `0/0/96/48` | `5.620` | `142.34` | `283.2` | `364.8 / 361.8` | **`+81.6 / +78.6 px`** | `+292.5` |
| `2048×1536` | `0/0/0/0` | `6.744` | `113.87` | `188.2` | `419.8 / 417.5` | **`+231.6 / +229.3 px`** | `+438.8` |
| `2048×1536` iPad Home | `0/0/40/0` | `6.744` | `113.87` | `188.2` | `419.8 / 417.5` | **`+231.6 / +229.3 px`** | `+398.8` |

---

## 3. Результаты проверок (VERIFIED)

- **Static checks:** `./Scripts/run-static-checks.sh` — **PASS** (`38/38` unittest + `Static Unity checks: PASS (version, packages, .meta, GUID, Assembly Definitions)`).
- **Android exporter unit tests:** `python3 -m unittest discover -s Scripts/tests -p "test_android_export.py"` — **12/12 PASS**.
- **Git whitespace/conflict check:** `git diff --check` — **PASS** (exit 0, 0 предупреждений).
- **EditMode suite:** `./Scripts/run-edit-mode-tests.sh` — **1390 / 1390 PASS** (`Failed: 0`, `Skipped: 0`, `Inconclusive: 0`), включая 15 новых тестов в `BattlefieldHybridEditModeTests` (камера, адаптивный `orthoSize`, все 10 профилей `StartWave ↔ Heart ≥ 15 px`, габарит Сердца `≤ 1.35 u`, 3 unlit-слоя спокойного фона B, жизненный цикл `SealHeartView`, повторная генерация `BattleSceneBuilder.Build()`).
- **PlayMode suite:** `./Scripts/run-play-mode-tests.sh` — **137 / 137 PASS** (`Failed: 0`, `Skipped: 0`, `Inconclusive: 0`), включая `BattlefieldHybridPlayModeTests`:
  - `Ar2b02`: выбор всех 4 соседних клеток Сердца `(4,3), (5,3), (4,1), (5,1)`, отклонение `(4,2)` и `(5,2)`, выбор нижнего ряда `z = -4` при `48 px` gesture inset с переключением панели вверх (`BuildDrawerAtTop == true`), плюс полный существующий suite всех 81 строительных и 15 заблокированных клеток (`BattleEnvironmentPlayModeTests`).
  - `Ar2b04`: реальный прорыв врага (`BaseHealth 20→19`) запускает короткий кораллово-алый импульс `SealHeartView`, `Pause` замораживает idle/импульс, `Resume` не делает catch-up скачка, `Continue` и `New Game` через `MainMenu` чисто сбрасывают эффект.
  - `Ar2b03`: реальный `EightWaveAbilityBossV2` (Волна 8: `Shade` + `Rift Warden`) со всеми 6 семействами L3 (включая передние L3), валидные `Muzzle`-точки, `InkEnemyView` + `Occlusion` stencil и `EnemyHealthBarView`.
- **Android APK (`0.1.0`, `versionCode 3`):** см. раздел 4 ниже (заполняется после сборки на чистом commit).

---

## 4. Android APK для TECNO Spark 40

- **Команда сборки:** `python3 Scripts/export-android.py --version 0.1.0 --version-code 3`
- **APK (локальный ignored-артефакт):** `Builds/Android/0.1.0-3/veilward-0.1.0-vc3.apk`
- **Размер:** `61,160,119` байт (`58.3 MB`)
- **SHA-256:** `99d7133ff20ad3472e447f454e0a9d043b978b0466ac2b1f0d041eb323f50bf4`
- **`sourceSHA` сборки:** `d6fcfbd6ff17b5baf64ccb1ecad2501e7a2a822b` (следующий коммит в ветке обновляет только данный `validation.md` этим чеком)
- **Контракт и аудит (`Builds/Android/0.1.0-3/apk-audit.json` & `veilward-android-build.json`):**
  - `applicationId`: `com.veilward.spiritdefense`
  - `versionName / versionCode`: `0.1.0 / 3`
  - `scriptingBackend / ABI`: `IL2CPP / arm64-v8a` (`6` native `.so`)
  - `minSdk / targetSdk`: `29 / 36`
  - `graphicsApis / usesGlEs`: `OpenGLES3 / 0x30000`
  - `screenOrientation / portraitFeature`: `11 (userLandscape) / false`
  - `contentId`: `eight-wave-ability-boss-v2` (`Assets/_Game/Configs/EightWaveAbilityBossV2.asset`)
  - `apksignerVerified`: `true` (`v2`, `debug-local`), `zipIntegrity`: `PASS` (`496` entries)
  - `tracked-drift.json`: `semanticDriftFiles = {}`, `unexpectedTrackedFiles = []`, `5` подтверждённых Unity serialization-only derived-файлов (`DefaultVolumeProfile`, `Mobile_RPAsset`, `UniversalRenderPipelineGlobalSettings`, `ProjectSettings`, `UnityConnectSettings`) проверены и откачены перед финальным push.
- **Установка на TECNO Spark 40 (`adb`):**
  ```bash
  adb install -r Builds/Android/0.1.0-3/veilward-0.1.0-vc3.apk
  adb shell monkey -p com.veilward.spiritdefense -c android.intent.category.LAUNCHER 1
  ```

---

## 5. NOT VERIFIED / BLOCKED

- **Физический телефон TECNO Spark 40 (`AND1-08` / ручная проверка APK на железе):** **NOT VERIFIED** — APK собран и прошёл `aapt2`/`apksigner`/ZIP-аудит локально, но ручная установка и живой плейтест на физическом TECNO Spark 40 ожидают проверки владельцем (команда установки указана в разделе 4).
- **Физический iPhone / Metal / TestFlight:** **NOT VERIFIED / BLOCKED** (Device Deferred QA `#53/#54/#55`).
- **Баланс (`BALANCE.1`):** намеренно не затрагивался; стартует отдельной задачей после приёмки игрового поля.
