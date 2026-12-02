# ART.REWORK.2b — Validation & Evidence (Hybrid A + Calm Background B)

- **Branch:** `art-rework2b-battlefield-hybrid` ([PR #131](https://github.com/AlexeyKravtsov95/Veilward/pull/131))
- **Base:** `origin/main` (`9cde1e5`, PR #130)
- **Specification:** [Docs/ART_REWORK_2B_BATTLEFIELD.md](../../ART_REWORK_2B_BATTLEFIELD.md) · [Docs/ART_REWORK_2A_BATTLEFIELD_CONCEPT.md](../../ART_REWORK_2A_BATTLEFIELD_CONCEPT.md)
- **Regression contract:** `AR2B-01`…`AR2B-06` in [Docs/REGRESSION.md](../../REGRESSION.md)
- **Unity:** `6000.3.28f1`, URP `17.3.0`, Quality `Mobile` (`Mobile_RPAsset.asset`), 0 новых packages, 0 новых Render Features.

---

## 1. Сравнение текущего и исправленного GameView (`1600×720`, одинаковая камера)

| Состояние (`1600×720`, одинаковая камера) | Предыдущая ревизия PR #131 (`before-polish/`) | Исправленная ревизия (`frames/`) |
|---|---|---|
| **Пустое поле** (террасы, истоки воды в каменных чашах, облака под утёсом, вход под ториями, дорога к ступеням святилища, фон B) | [01-current-1600x720-empty.png](before-polish/01-current-1600x720-empty.png) | [00-after-1600x720-empty.png](frames/00-after-1600x720-empty.png) |
| **Строительство** (6 семейств L3, выбор `(4,3)` у Сердца Печати, панель строительства, читаемость площадки) | [02-current-1600x720-building.png](before-polish/02-current-1600x720-building.png) | [01-after-1600x720-prep-6families.png](frames/01-after-1600x720-prep-6families.png) |
| **Плотный бой с боссом** (Волна 8: все 6 L3 + `Shade` + `Rift Warden`, проход под ториями, статусы, HP, снаряды, спокойный фон B) | [03-current-1600x720-boss-dense.png](before-polish/03-current-1600x720-boss-dense.png) | [03-after-1600x720-boss-dense.png](frames/03-after-1600x720-boss-dense.png) |

### Дополнительные реальные кадры (`Quality = Mobile`)

| Сценарий | Baseline (`ART.REWORK.2a`) | Исправленный Hybrid A + B (`ART.REWORK.2b`) |
|---|---|---|
| Нижний ряд `(-4,-4)` на `1600×720` + Spark 40 cutout/gesture (`80/0/48/0`) + верхняя панель строительства | — | [02-after-1600x720-prep-bottomrow-topdock.png](frames/02-after-1600x720-prep-bottomrow-topdock.png) |
| Прорыв врага `1600×720`: реальное падение `BaseHealth 20→19`, кораллово-алый импульс Сердца (`0.55 с`) | — | [04-after-1600x720-heart-leak-pulse.png](frames/04-after-1600x720-heart-leak-pulse.png) |
| Preparation `1600×900` (6 семейств L3, `(4,3)` выбран) | [07-baseline-1600x900-prep-6families.png](../ART.REWORK.2a/baseline/07-baseline-1600x900-prep-6families.png) | [05-after-1600x900-prep-6families.png](frames/05-after-1600x900-prep-6families.png) |
| Плотный бой `1600×900`: все 6 L3 + `Shade` + `Rift Warden` + Boss HUD | [04-baseline-1600x900-boss-dense.png](../ART.REWORK.2a/baseline/04-baseline-1600x900-boss-dense.png) | [06-after-1600x900-boss-dense.png](frames/06-after-1600x900-boss-dense.png) |
| Узкий `1136×640` Preparation | [05-baseline-1136x640-narrow.png](../ART.REWORK.2a/baseline/05-baseline-1136x640-narrow.png) | [07-after-1136x640-narrow.png](frames/07-after-1136x640-narrow.png) |
| Планшет `2560×1600` с системными полосами `0/0/96/48` (`48 px` сверху) | — | [08-after-2560x1600-tablet-topbar.png](frames/08-after-2560x1600-tablet-topbar.png) |
| Планшет `2048×1536` (`4:3`, адаптивный `orthoSize = 6.744`) | [06-baseline-2048x1536-tablet.png](../ART.REWORK.2a/baseline/06-baseline-2048x1536-tablet.png) | [09-after-2048x1536-tablet.png](frames/09-after-2048x1536-tablet.png) |

---

## 2. Повторные замеры зазоров Сердца (`clearance-measurements.json`)

Камера без изменений: `position = (-2.2, 10.6, -13.6)`, `lookAt = (-0.5, 0.18, -0.15)`, `baseOrthoSize = 5.45`, `referenceMinAspect = 1.65` (`BattleCameraFraming`).
Полный JSON: [clearance-measurements.json](clearance-measurements.json).

| Профиль | Insets (L/R/B/T px) | `orthoSize` | `px / unit` | Нижний край `Start Wave` (px сверху) | Верхний край Сердца idle / leak (px сверху) | Зазор `Start Wave ↔ Сердце` idle / leak (треб. `≥ 15 px`) | Запас нижнего ряда `z=-4` до safe bottom (px) |
|---|---:|---:|---:|---:|---:|---:|---:|
| `1600×720` | `0/0/0/0` | `5.450` | `66.06` | `122.4` | `162.0 / 162.5` | **`+39.6 / +40.1 px`** | `+179.2` |
| `1600×720` Spark 40 Left | `80/0/48/0` | `5.450` | `66.06` | `122.4` | `162.0 / 162.5` | **`+39.6 / +40.1 px`** | `+131.2` |
| `1600×720` Spark 40 Right | `0/80/48/0` | `5.450` | `66.06` | `122.4` | `162.0 / 162.5` | **`+39.6 / +40.1 px`** | `+131.2` |
| `1600×900` | `0/0/0/0` | `5.450` | `82.57` | `147.0` | `202.5 / 203.1` | **`+55.5 / +56.1 px`** | `+223.9` |
| `1600×900` Narrow + 3-btn | `70/120/0/0` | `5.450` | `82.57` | `147.0` | `202.5 / 203.1` | **`+55.5 / +56.1 px`** | `+223.9` |
| `1136×640` | `0/0/0/0` | `5.450` | `58.72` | `104.4` | `144.0 / 144.5` | **`+39.6 / +40.1 px`** | `+159.2` |
| `2560×1600` | `0/0/0/0` | `5.620` | `142.34` | `235.2` | `373.3 / 374.4` | **`+138.1 / +139.2 px`** | `+410.3` |
| **`2560×1600` Tablet Bars** | **`0/0/96/48`** | **`5.620`** | **`142.34`** | **`283.2`** | **`373.3 / 374.4`** | **`+90.1 / +91.2 px`** | **`+314.3`** |
| `2048×1536` | `0/0/0/0` | `6.744` | `113.87` | `188.2` | `426.7 / 427.5` | **`+238.5 / +239.3 px`** | `+456.2` |
| `2048×1536` iPad Home | `0/0/40/0` | `6.744` | `113.87` | `188.2` | `426.7 / 427.5` | **`+238.5 / +239.3 px`** | `+416.2` |

---

## 3. Результаты проверок (VERIFIED)

- **Static checks:** `./Scripts/run-static-checks.sh` — **PASS** (`38/38` unittest + `Static Unity checks: PASS (version, packages, .meta, GUID, Assembly Definitions)`).
- **Android exporter unit tests:** `python3 -m unittest discover -s Scripts/tests -p "test_android_export.py"` — **12/12 PASS**.
- **Git whitespace/conflict check:** `git diff --check` — **PASS** (exit 0, 0 предупреждений).
- **EditMode suite:** `./Scripts/run-edit-mode-tests.sh` — **1390 / 1390 PASS** (`Failed: 0`, `Skipped: 0`, `Inconclusive: 0`), включая усиленные проверки `BattlefieldHybridEditModeTests` (зазор `StartWave ↔ Сердце ≥ 15 px` в **обоих** состояниях `idle` и `leak` на всех 10 профилях, компактный подиум `≤ 1.35 u`, непрерывность дороги `0..14 u`, 3-слойный фон B, жизненный цикл `SealHeartView`, повторная генерация `BattleSceneBuilder.Build()`).
- **PlayMode suite:** `./Scripts/run-play-mode-tests.sh` — **137 / 137 PASS** (`Failed: 0`, `Skipped: 0`, `Inconclusive: 0`), включая `BattlefieldHybridPlayModeTests` (`Ar2b02` — все 4 соседние клетки Сердца `(4,3), (5,3), (4,1), (5,1)`, отклонение `(4,2)`/`(5,2)` и нижний ряд `z = -4` с `48 px` gesture inset + верхняя панель строительства; `Ar2b04` — реальный прорыв `BaseHealth`, пауза/возобновление и сброс при `Continue`/`New Game`; `Ar2b03` — реальный `EightWaveAbilityBossV2` с `Shade`, `Rift Warden` и 6 L3-башнями) и полный обход 81 строительной / 15 заблокированных клеток (`BattleEnvironmentPlayModeTests`).

---

## 4. Android APK для TECNO Spark 40

- **Команда сборки:** `python3 Scripts/export-android.py --version 0.1.0 --version-code 3`
- **APK (локальный ignored-артефакт):** `Builds/Android/0.1.0-3/veilward-0.1.0-vc3.apk`
- **Размер:** `61,902,265` байт (`59.0 MB`)
- **SHA-256:** `b09fa7069ae7c7ecaeae9c28d2578c9386490bf50d2c4e700190777ced3f34ae`
- **`sourceSHA` сборки:** `dbf8e8bbcd373beb56326fb5dd63a40902d58781` (следующий коммит обновляет только данный `validation.md` этим чеком)
- **Контракт и аудит (`Builds/Android/0.1.0-3/apk-audit.json` & `veilward-android-build.json`):**
  - `applicationId`: `com.veilward.spiritdefense`
  - `versionName / versionCode`: `0.1.0 / 3`
  - `scriptingBackend / ABI`: `IL2CPP / arm64-v8a` (`6` native `.so`)
  - `minSdk / targetSdk`: `29 / 36`
  - `graphicsApis / usesGlEs`: `OpenGLES3 / 0x30000`
  - `screenOrientation / portraitFeature`: `11 (userLandscape) / false`
  - `contentId`: `eight-wave-ability-boss-v2` (`Assets/_Game/Configs/EightWaveAbilityBossV2.asset`)
  - `apksignerVerified`: `true` (`v2`, `debug-local`), `zipIntegrity`: `PASS` (`499` entries)
  - `tracked-drift.json`: `semanticDriftFiles = {}`, `unexpectedTrackedFiles = []`, `5` подтверждённых Unity serialization-only derived-файлов проверены и откачены перед push.
- **Установка на TECNO Spark 40 (`adb`):**
  ```bash
  adb install -r Builds/Android/0.1.0-3/veilward-0.1.0-vc3.apk
  adb shell monkey -p com.veilward.spiritdefense -c android.intent.category.LAUNCHER 1
  ```

---

## 5. NOT VERIFIED / BLOCKED

- **Физический телефон TECNO Spark 40 (`AND1-08` / ручная проверка APK на устройстве):** **NOT VERIFIED** — APK пересобрана и прошла локальный `aapt2`/`apksigner`/ZIP-аудит, но живой запуск и проверка на телефоне ожидают владельца.
- **Физический iPhone / Metal / TestFlight:** **NOT VERIFIED / BLOCKED** (Device Deferred QA `#53/#54/#55`).
- **Баланс (`BALANCE.1`):** намеренно не затрагивался; стартует отдельной задачей после приёмки игрового поля.
