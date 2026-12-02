# ANDROID.2 — Device Compatibility Validation & Evidence Report

- **Задача:** Refs #127, Refs #123, Refs #33, Refs #53, Refs #125, Refs #126 (issue #127 **не закрывается** до подтверждения physical gate `AND1-08` на физическом Android).
- **PR:** #128 (revision 2 после review HEAD `13b962364df11af3fd90ef9e1230ad192ca76279`)
- **Ветка:** `android2-device-compatibility`
- **База:** `origin/main` `3cabe05` (merge PR #124 `android1-build-foundation`, reviewed HEAD `4b8a25e625d6a334fe0f2b66fc10d5d5da7017ae`)
- **Проверенный test SHA (full EditMode + full graphical PlayMode + static/exporter):** `50c2fe1a39c0cdea89991405f5a6a7b2fcdbc434`
- **Проверенный APK build SHA (runtime/player/build код идентичен `50c2fe1a`; после `317e0080` изменялись только PlayMode-тест и документация):** `317e0080728f162e6c13415b7bff10d74d4c94f6`
- **Спецификация:** [ANDROID2_DEVICE_COMPATIBILITY.md](../../ANDROID2_DEVICE_COMPATIBILITY.md)
- **Дата прогона:** 2026-12-02

## 1. Реальная сборка APK `0.1.0` (`versionCode 2`) и SDK-аудит (VERIFIED)

Собрана из существующего checkout без новых worktree/клонов с переиспользованием `Library` и проверкой source provenance:

```bash
python3 Scripts/export-android.py --version 0.1.0 --version-code 2
```

- **Локальный путь APK (ignored):** `Builds/Android/0.1.0-2/veilward-0.1.0-vc2.apk` (в Git не коммитится)
- **Размер APK:** `58,234,953` bytes (~55.5 MB)
- **SHA256 APK:** `1bccba816987f014ea7c84498c34eb78b31096f11938b70acd6fdbd40dc622cb`
- **Source SHA:** `317e0080728f162e6c13415b7bff10d74d4c94f6`
- **JSON Receipt:** [veilward-android-build.json](veilward-android-build.json) (`com.veilward.spiritdefense`, `0.1.0` / `versionCode 2`, Unity `6000.3.28f1`, `minSdk 29`, `targetSdk 36`, `IL2CPP`, `ARM64`/`arm64-v8a`, `OpenGLES3`, `Bootstrap → MainMenu → Battle`, `eight-wave-ability-boss-v2`, `signingMode: debug-local`, `warnings: 1`)
- **SDK Manifest / Orientation / ABI / Signature Audit:** [apk-audit.json](apk-audit.json)
  - ZIP integrity: `PASS` (`485` entries), ABI строго `["arm64-v8a"]` (`libil2cpp.so`, `libunity.so`, `libgame.so`, `libmain.so`, `libc++_shared.so`, `lib_burst_generated.so`)
  - `aapt2 dump badging` & `xmltree AndroidManifest.xml`: `uses-gl-es: '0x30000'`, `portraitFeature: false`, **`screenOrientation: 11` (`userLandscape`)**, `launchable-activity: com.unity3d.player.UnityPlayerGameActivity`
  - `apksigner verify`: `Verifies` (`v2`, `Android Debug`)
- **Tracked Drift Audit:** [tracked-drift.json](tracked-drift.json) · [tracked-drift.patch](tracked-drift.patch)
  - `headChanged: false`, `unexpectedTrackedFiles: []`, `semanticDriftFiles: {}`, `newProjectUntrackedFiles: []`, `newProjectIgnoredFiles: []`; зафиксированы только те же 5 строго провалидированных Unity derived serialization-файлов (`autoResetPerformed: false`), явно откачены перед коммитом evidence.

## 2. Матрица приёмки (строгое разделение источников и VERIFIED vs NOT VERIFIED / BLOCKED)

| ID | Область | Статус | Источник доказательств и факты |
|---|---|---|---|
| `AND2-01` | Input / touch / системный Back | **VERIFIED (Editor + Android 15 Emulator)**; Physical — см. `AND1-08` | Исправлено залипание `_heldPointers` после `OnApplicationPause`/`OnApplicationFocus` с подавлением ghost tap без регрессии `RegBattle205`; реализована полная политика Back (`MainMenu` Music modal → close, root → no-op; `Battle`: `Pause → Resume`, `Sell/Ability/Inspector/Placement → cancel/close`, `ElementChoice` → сброс preview → `Pause`, свободный `Battle → Pause`, `Result → no-op`). Проверено в `AndroidCompatibilityPlayModeTests` (4/4 PASS) и вживую на Android 15 `Pixel_9a` emulator (APK `vc2`). |
| `AND2-02` | Dual-landscape orientation / Safe Area / API 36 Edge-to-Edge | **VERIFIED (Editor + Android 15 Phone & Tablet Emulators)**; Physical — см. `AND1-08` | Baseline `vc1` воспроизводимо блокировался на `ROTATION_90` (`screenOrientation=0`). Исправлено в `AndroidBuild.cs` (`userLandscape=11` в манифесте без изменения `ProjectSettings.asset`/iOS) + `BootstrapLoader.ConfigureAndroidDualLandscape()` (runtime Android `AutoRotation` для `LandscapeLeft`/`LandscapeRight`). Проверено на `Pixel_9a`: `ROTATION_90` (`SCREEN_ORIENTATION_LANDSCAPE`) и `ROTATION_270` (`SCREEN_ORIENTATION_REVERSE_LANDSCAPE`). `BattleHudSafeArea` клампит `[0,1]` и отбрасывает вырожденные rects; `Placement Panel` адаптивно вписывается в узкую safe area (cutout + 3-button nav) при `fit == 1f` на стандартных профилях; 6 Android phone/tablet профилей прошли `AndroidCompatibilityEditModeTests` (0 overlap, touch floor `>= 44` dp/pt). |
| `AND2-03` | Lifecycle / Audio | **VERIFIED (Editor + Android 15 Emulator lifecycle)**; Android-native audio-route hardware — **NOT VERIFIED / BLOCKED** | `Home → Resume` в бою на `Pixel_9a` сохраняет latched `Pause Dialog` без авто-снятия и catch-up. В `VeilwardMusicPlayer` добавлено восстановление после `AudioSettings.OnAudioConfigurationChanged` (без дублей источников и без авто-снятия паузы), в `MusicSettingsPanel` — сохранение dirty-настроек при `OnApplicationFocus(false)`. Подтверждено `AndroidCompatibilityPlayModeTests.And2_03` в активном графическом Editor с реальным аудиовыходом, включая полный цикл `Pause → DSP Stop + OnAudioConfigurationChanged → Resume` (отсутствие авто-возобновления в паузе, восстановление `isPlaying`, синхронизация `AudioMixer` volume `-7.54 dB` / `0.42` и реальное продвижение `AudioSource.timeSamples` после Resume). Это Editor callback, **не** заменяющий Android-native Bluetooth/headset PASS. |
| `AND2-04` | Saves / Continue / Rollback | **VERIFIED (Editor + Android 15 Emulator force-stop)**; Physical + airplane mode — см. `AND1-08` | Проверено в `AndroidCompatibilityPlayModeTests.And2_04` и вживую на `Pixel_9a` emulator: `New Game → FLAME → Build FLAME` (`Gold 150 → 80`) → `Start Wave` → `adb shell am force-stop com.veilward.spiritdefense` mid-Combat → relaunch → `Continue` (`Saved at wave 1.`) → чистый откат в Wave 1 Preparation (`Heart 20`, `Gold 80`, 1 башня FLAME, без дублирования наград, 0 crash/exception). Offline/corrupt fixtures покрыты существующими PlayMode/EditMode тестами без разрушения пользовательских сохранений. |
| `AND2-05` | APK `0.1.0 vc2` Build & Exporter Audit | **VERIFIED** | Реальная APK `0.1.0 vc2` собрана на `317e0080`, прошла `aapt2` (`0x30000`, `screenOrientation=11`, `portrait=false`), `apksigner` (`v2`), ZIP `arm64-v8a`, `test_android_export.py` (12/12), `test_ios_export.py` (22/22), `AndroidBuildTests`, `IosBuildTests`. iOS contract не изменён. |
| `AND2-06` | Multi-device Android Emulator Layout (`Pixel_9a` + `Pixel_Tablet`) | **VERIFIED (Emulator only)** | Проверена актуальная APK `0.1.0 vc2` (`317e0080`) на `Pixel_9a` (`1080×2424`, 420 dpi, Android 15 API 35) и `Pixel_Tablet` (`2560×1600`, 320 dpi, Android 15 API 35): 0 обрезаний, 0 перекрытий, 0 crash/exception в `logcat`. Скриншоты ниже явно помечены как Emulator. |
| `AND1-08` | Physical Android Smoke (TECNO Spark 40 / `TECNO KM5n`, Android 15 API 35) | **NOT VERIFIED / BLOCKED** | На момент старта аудита устройство было подключено с заблокированным экраном (keyguard), а к моменту сборки финальной APK `0.1.0 vc2` (`317e0080`) было отключено (`adb devices -l` пуст). Physical smoke, реальные touch/cutout/жесты на железе, реальное аудиопрерывание/Bluetooth, airplane mode и OpenGLES3 на Mali-G52 **НЕ подтверждены** и требуют ручного прогона владельцем (инструкция в §5). |

## 3. Quality Gates и тесты

Прогнаны на точном SHA **`50c2fe1a39c0cdea89991405f5a6a7b2fcdbc434`** (в активном графическом Unity Editor `6000.3.28f1` с активным аудиовыходом):

| Проверка | Команда | Результат | Статус |
|---|---|---|---|
| Android exporter tests (incl. `userLandscape=11` / `sensorLandscape=6` & negative controls) | `python3 Scripts/tests/test_android_export.py` | **12 / 12 PASS** (0 failed/skipped) | **VERIFIED** |
| iOS exporter contract tests (не изменён) | `python3 Scripts/tests/test_ios_export.py` | **22 / 22 PASS** (0 failed/skipped) | **VERIFIED** |
| Static checks (self-tests + Unity version/packages/.meta/GUID/asmdef) | `./Scripts/run-static-checks.sh` | **38 / 38 self-tests PASS** + **Static Unity checks PASS** | **VERIFIED** |
| Unity EditMode suite (`auto`, активный Editor, SHA `50c2fe1a`) | `./Scripts/run-edit-mode-tests.sh` | **1371 / 1371 PASS** (0 failed, 0 inconclusive, 0 skipped; включает 7 новых `AndroidCompatibilityEditModeTests` и обновлённый `AndroidBuildTests`) | **VERIFIED** |
| Полный Unity PlayMode suite (`auto`, активный графический Editor с аудиовыходом, SHA `50c2fe1a`) | `./Scripts/run-play-mode-tests.sh` | **134 / 134 PASS** (0 failed, 0 inconclusive, 0 skipped; `146.73s`; без music timing flake; включает все 4 `AndroidCompatibilityPlayModeTests`, в т.ч. `Pause → DSP Stop + OnAudioConfigurationChanged → Resume`, все `BasicProjectilePlayModeTests` и все `MusicIntegrationPlayModeTests`) | **VERIFIED** |
| Whitespace / diff cleanliness | `git diff --check` | **PASS** (exit 0) | **VERIFIED** |

## 4. Emulator Evidence (Android 15, APK `0.1.0 vc2`, `sourceSHA 317e0080`)

> **Важно:** Все кадры ниже сняты на **Android Emulator** (`Pixel_9a` и `Pixel_Tablet`, Android 15 API 35, `arm64-v8a`) и **не** заменяют physical device PASS (`AND1-08`).

- **Phone (`Pixel_9a`, `1080×2424`, 420 dpi, Android 15):**
  - [LandscapeLeft MainMenu (`ROTATION_90`)](emulator-pixel9a-01-mainmenu-rot90.png)
  - [LandscapeRight MainMenu (`ROTATION_270`, `SCREEN_ORIENTATION_REVERSE_LANDSCAPE`)](emulator-pixel9a-02-mainmenu-rot270.png)
  - [ElementChoice — Back #1 сбросил превью FLAME](emulator-pixel9a-03-element-choice-back-pause.png)
  - [Battle — построена FLAME (`Heart 20`, `Gold 80`, `Wave 1/8`)](emulator-pixel9a-04-battle-built.png)
  - [Mid-Combat → Home → Resume: автоматическая пауза сохранена (`In battle`, `Paused`)](emulator-pixel9a-05-combat-home-paused.png)
  - [После `force-stop` mid-Combat → перезапуск: `MainMenu` (`Saved at wave 1.`, `Continue` активна)](emulator-pixel9a-06-mainmenu-continue.png)
  - [После `Continue`: чистый откат в Wave 1 Preparation (`Heart 20`, `Gold 80`, 1 башня FLAME, без дублирования наград)](emulator-pixel9a-07-after-forcestop-continue.png)
- **Tablet (`Pixel_Tablet`, `2560×1600`, 320 dpi, Android 15):**
  - [MainMenu (16:10 tablet)](emulator-tablet-01-mainmenu.png)
  - [ElementChoice (16:10 tablet)](emulator-tablet-02-element-choice.png)
  - [Battle + Placement Panel (16:10 tablet, все 6 школ + Build/Cancel в safe area)](emulator-tablet-03-battle-placement.png)

## 5. Инструкция и чеклист для физического Android (`AND1-08` — TECNO Spark 40)

Подключить **разблокированный** TECNO Spark 40 по USB (USB Debugging включена), выполнить из корня репозитория (серийные номера устройств не публиковать в Git/PR):

```bash
set -euo pipefail
APK_PATH="$PWD/Builds/Android/0.1.0-2/veilward-0.1.0-vc2.apk"
APP_ID="com.veilward.spiritdefense"

# 1. Проверить подключение и безопасные метаданные устройства
adb devices -l
adb shell getprop ro.product.manufacturer
adb shell getprop ro.product.model
adb shell getprop ro.build.version.release
adb shell getprop ro.build.version.sdk

# 2. Установить актуальную APK 0.1.0 vc2 поверх текущей без сброса данных (-r)
adb install -r "$APK_PATH"

# 3. Очистить logcat и запустить
adb logcat -c
adb shell monkey -p "$APP_ID" -c android.intent.category.LAUNCHER 1

# 4. В отдельном окне сохранить logcat в ignored-каталог (проверить OpenGL ES 3.x и 0 crash/exception)
adb logcat -v time Unity:V AndroidRuntime:E CRASH:E '*:S' > Builds/Android/0.1.0-2/device-logcat-private.txt
```

**Короткий ручной чеклист (5–7 мин):**
1. **Ориентация и safe area:** повернуть телефон на 180° в обе стороны (LandscapeLeft ↔ LandscapeRight при включённом Auto-Rotate) — экран переворачивается, портрет не включается, камера-вырез и системные жесты/панель навигации не перекрывают кнопки `MainMenu`, `Music`, `Battle HUD`, `Placement Panel`, `Pause`, `ElementChoice`.
2. **Touch и системный Back:** открыть `Music` в `MainMenu` → жест/кнопка Back закрывает окно; Back на корне `MainMenu` не роняет приложение; в `Battle` на `ElementChoice` выбрать `FLAME` → Back сбрасывает выбор → второй Back открывает `Pause` → третий Back возвращает `ElementChoice`. Проверить drag с UI на поле, быстрый двойной тап по `Build`/`Upgrade`/`Start Wave` (без дублирования команды).
3. **Бой, Pause/Resume и музыка:** построить башню, нажать `Start Wave`, свернуть кнопкой Home и/или заблокировать экран (lock/unlock) → вернуться в игру: `Paused` удерживается, музыка и бой заморожены, после `Resume` поле реагирует на тапы без залипания, музыка продолжается без скачка; при возможности проверить подключение/отключение наушников (аудиовыход).
4. **Checkpoint → `force-stop` → `Continue` (и offline/airplane mode):** в Preparation (или во время волны) запомнить `Heart / Gold / Wave / башни`, выполнить:
   ```bash
   adb shell am force-stop com.veilward.spiritdefense
   adb shell monkey -p com.veilward.spiritdefense -c android.intent.category.LAUNCHER 1
   ```
   Нажать `Continue` — убедиться, что восстановлен последний safe checkpoint (или откат прерванной волны в Preparation) с точным совпадением `Heart / Gold / Wave / башни`, без дублирования наград.
5. **Logcat:** проверить в `Builds/Android/0.1.0-2/device-logcat-private.txt` фактический Graphics API (`OpenGL ES 3.x`) и отсутствие `FATAL EXCEPTION` / `Exception` / crash.
