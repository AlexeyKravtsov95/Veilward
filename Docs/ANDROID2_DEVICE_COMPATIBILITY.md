# ANDROID.2 — Device Compatibility: touch, safe area, lifecycle и saves

Статус: IN PROGRESS; Refs #127, #123, #33, #53, #125, #126. Основа: `origin/main` `3cabe05` (merge PR #124 `android1-build-foundation`, reviewed HEAD `4b8a25e625d6a334fe0f2b66fc10d5d5da7017ae`).

## 1. Scope и границы

Цель этапа — провести baseline audit текущего production vertical slice (`eight-wave-ability-boss-v2`, Unity `6000.3.28f1`, URP `17.3.0`, Android `IL2CPP/ARM64`, `minSdk 29`, `targetSdk 36`, `OpenGLES3`), воспроизвести и минимально устранить реальные дефекты совместимости Android в области input/touch, системного Back, layout/safe area/edge-to-edge, lifecycle/audio и saves/Continue, покрыть их regression tests и проверить новую локальную APK (`0.1.0`, `versionCode 2`).

**В scope входит:**
- baseline audit runtime-кода, манифеста APK `0.1.0 vc1`, документации Android 16 (API 36) edge-to-edge / Unity `6000.3` и воспроизведение на Android 15 emulator (`Pixel_9a`, `Pixel_Tablet`);
- минимальные исправления только воспроизведённых/подтверждённых дефектов совместимости без изменения Domain, баланса, schema 4, принятого арта/музыки/UI-стиля, версии Unity/packages и iOS-контракта;
- regression tests в EditMode, PlayMode и Python (`test_android_export.py`);
- сборка и аудит новой локальной APK `0.1.0` (`versionCode 2`) через существующий `Scripts/export-android.py`;
- матрица приёмки с явным разделением источников доказательств (Editor vs Android Emulator vs Physical Android) и честной разметкой **VERIFIED / NOT VERIFIED / BLOCKED** (включая перенесённый `AND1-08` на физическом TECNO Spark 40).

**Вне scope (не изменяются):**
- кнопка/режим `×2` (`#125`), ребаланс волн/экономики (`#126`), tutorial (`#51`), SFX (`#49`), локализация (`#50`), AAB/signing/Google Play (`ANDROID.4`), FPS/thermal/Vulkan vs GLES comparison (`ANDROID.3`);
- Domain (`Veilward.Domain`), save schema 4, старые goldens и replay traces, `Packages/manifest.json`, `Packages/packages-lock.json`, `ProjectVersion.txt`;
- iOS `PlayerSettings`, `IosBuild.cs`, `Scripts/export-ios.py`, `ProjectBootstrapTests` (`defaultInterfaceOrientation = LandscapeLeft` в `ProjectSettings.asset`);
- регенерация сохранённых сцен через scene builders и глобальный `Time.timeScale`.

## 2. Baseline Audit и воспроизведённые дефекты

Аудит кода, манифеста базовой APK `Builds/Android/0.1.0-1/veilward-0.1.0-vc1.apk` (`aapt2 dump xmltree AndroidManifest.xml`), исходников Unity `6000.3.28f1` `AndroidPlayer` и прогон на Android 15 emulator (`Pixel_9a`, API 35, `1080×2424`) выявили 5 конкретных дефектов:

1. **Блокировка второй landscape-ориентации (`screenOrientation=0` вместо `userLandscape=11` / `sensorLandscape=6`) — критический.**
   - `ProjectSettings.asset` фиксирует `defaultScreenOrientation: 3` (`UIOrientation.LandscapeLeft`, проверяется `ProjectBootstrapTests` для iOS). Из-за этого Unity записал в APK `android:screenOrientation=0` (`SCREEN_ORIENTATION_LANDSCAPE`), запрещающий поворот в `LandscapeRight`.
   - **Воспроизведение:** на `Pixel_9a` (Android 15) после `settings put system user_rotation 3` окно осталось на `ROTATION_90` вместо `ROTATION_270`.
   - **Минимальное исправление:** `AndroidBuild.Build()` временно переключает `PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation` (при `allowedAutorotateToLandscapeLeft = true`, `allowedAutorotateToLandscapeRight = true`, portrait = `false`, с сохранением `androidAutoRotationBehavior = 1`) только на время Android `BuildPlayer` и восстанавливает исходное значение в `finally`. Unity генерирует `android:screenOrientation="userLandscape"` (`11`), разрешая обе landscape-ориентации с учётом системного Auto-Rotate и запрещая portrait; `ProjectSettings.asset` и iOS не меняются. В `AndroidBuild.ValidateProject()` проверяются оба `allowedAutorotateToLandscapeLeft && allowedAutorotateToLandscapeRight`, а в `Scripts/export-android.py` добавляется аудит `screenOrientation in (6, 11)` (`sensorLandscape`/`userLandscape`) и отсутствия `portrait` в `AndroidManifest.xml`.

2. **Залипание `_heldPointers` после Android background / потери фокуса (`BattlePlacementController.cs`) — критический.**
   - `_heldPointers` добавляет `touchId` на `TouchPhase.Began` и очищается только при `Ended`/`Canceled` или `OnDisable()`. Когда Android уводит приложение в фон или забирает фокус (Home, экран блокировки, шторка уведомлений, системный жест), ОС обрывает поток касаний без доставки `Ended`/`Canceled`. После возврата `_heldPointers.Count > 0` делает `secondary == true` для всех последующих тапов по полю, полностью ломая выбор клеток и прицеливание способности до перезагрузки сцены.
   - **Минимальное исправление:** добавить `OnApplicationPause(bool)` и `OnApplicationFocus(bool)` в `BattlePlacementController`: очищать устаревшие `_heldPointers` и немедленно вызывать `SuppressPointerForCurrentFrame()` (подавляет текущий кадр и пере-захватывает только реально активные физические касания). Внутренняя игровая пауза (`RegBattle205`) не затрагивается.

3. **Неполная политика системного Back в `Battle` (`BattlePlayerHud.cs`) — высокий.**
   - На Android 15 (`UnityPlayerGameActivity`, `enableOnBackInvokedCallback=true`, `activeInputHandler=1`) проверено на `Pixel_9a`: `KEYCODE_BACK` доставляется в `Keyboard.current.escapeKey.wasPressedThisFrame` и закрывает модалку `MusicSettingsPanel` в `MainMenu` без выхода из приложения, а на корне `MainMenu` безопасен (no-op).
   - **Воспроизведённый дефект:** в `Battle` на обязательном экране `ElementChoice` при отсутствии выбранного превью (`PreviewOptionId == null`) нажатие Back вызывает `choice.CancelSelection()` (пустое действие), не давая открыть `Pause` с экрана выбора стихии.
   - **Явная политика Back:**
     - `MainMenu`: если открыта модалка `MusicSettingsPanel` → закрыть её; на корне `MainMenu` → безопасный no-op (не уничтожает сейв и не запускает New Game/Continue).
     - `Battle` (сверху вниз): `Pause` → `Resume()`; терминальный `Battle Result` (Victory/Defeat) → no-op (выход только явной кнопкой `Main Menu`); `Sell` → `CancelSellConfirmation()`; `Ability` → `CancelPreview()`; `Inspector` → `Close()`; `Placement` → `CancelSelection()`; `ElementChoice` → при активном `PreviewOptionId` сбросить превью (`CancelSelection()`), при пустом `PreviewOptionId` открыть `pause.Pause()` (безопасно скрывает `ElementChoice` под Pause Dialog без потери прогресса/сейва; `Resume` возвращает `ElementChoice`); иначе → `pause.Pause()`.

4. **Safe area clamping и переполнение `Placement Panel` на узких Android-профилях с cutout + nav bar (`BattleHudSafeArea.cs`, `BattlePlacementController.cs`) — высокий.**
   - **Анализ Android 16 (API 36) edge-to-edge (официальная документация Android Developers и Unity 6000.3):** на API 36 атрибут `windowOptOutEdgeToEdgeEnforcement` игнорируется, а начиная с Android 15 `PlayerSettings.Android.renderOutsideSafeArea` не действует — окно всегда рендерится edge-to-edge под системными панелями и display cutout, а безопасная область для интерактивного UI предоставляется через `Screen.safeArea`.
   - `BattleHudSafeArea.ApplySafeArea` не ограничивал нормализованные `min`/`max` диапазоном `[0, 1]` и не защищался от вырожденных/инвертированных прямоугольников и `null`-корней при переходных событиях ротации ОС.
   - При узком landscape (например 16:9 `1920×1080` DPR 3 с cutout + 3-button nav: безопасная ширина `~648–652` canvas units, или планшет 4:3 с боковыми insets) `Placement Panel` шириной `718` units выходит за границы safe area с обеих сторон.
   - **Минимальное исправление:** в `BattleHudSafeArea` — clamping `[0, 1]`, проверка `min < max` и `root != null`; в `BattlePlacementController` — пропорциональный fit-scale для `Placement Panel` (`fit = Clamp(Min(1, (safeWidth - 16) / drawerWidth), 0.75, 1)`) с отслеживанием изменения ширины safe root. На всех прежних профилях (`safeWidth >= 734`) `fit == 1.0f` (нулевое изменение iOS/Editor layout), на узких Android с cutout + nav панель целиком остаётся внутри safe area и сохраняет touch target `>= 44` logical dp/pt.

5. **Восстановление аудио после смены output / аудиопрерывания и сохранение настроек при потере фокуса (`VeilwardMusicPlayer.cs`, `MusicSettingsPanel.cs`) — средний.**
   - `VeilwardMusicPlayer` не был подписан на `AudioSettings.OnAudioConfigurationChanged`: при переключении аудиовыхода на Android (Bluetooth/наушники/динамик) DSP перезапускается, `AudioMixer`-параметры могут сбрасываться, а активный `AudioSource` останавливается.
   - `MusicSettingsPanel` сбрасывал `_dirty` в `PlayerPrefs` при `OnApplicationPause(true)` / `OnDisable` / `OnDestroy`, но не при `OnApplicationFocus(false)`.
   - **Минимальное исправление:** подписка `VeilwardMusicPlayer` на `AudioSettings.OnAudioConfigurationChanged` с безопасным пере-применением mixer-параметров и восстановлением воспроизведения только если `!IsEffectivelyPaused` (при паузе источники остаются замороженными, дубли источников не создаются, `pitch == 1f`, позиция цикла сохраняется); вызов `FlushIfDirty()` в `MusicSettingsPanel.OnApplicationFocus(false)`.

## 3. Acceptance Matrix и Regression Scenarios (`AND2-01…AND2-07` + `AND1-08`)

| ID | Область | Проверяемый контракт | Автоматизация / доказательства |
|---|---|---|---|
| `AND2-01` | Input / touch / Back | Tap/select, build/upgrade/sell, ability, inspector, element choice, UI modal isolation, drag-off-UI, multitouch/rapid double tap без повторных команд/наград; очистка залипших `_heldPointers` при `OnApplicationPause`/`OnApplicationFocus` с подавлением ghost tap; полная политика системного Back в `MainMenu` и `Battle` (включая `ElementChoice` → clear preview → Pause, `Battle Result` no-op). | `AndroidCompatibilityPlayModeTests`; `ProductionUiPlayModeTests`; Emulator & Physical smoke |
| `AND2-02` | Orientation / Safe Area / Edge-to-Edge | Android APK генерирует `screenOrientation=6` (`sensorLandscape`) без изменения `ProjectSettings.asset`/iOS; обе landscape-ориентации работают на Android; `BattleHudSafeArea` клампит `[0,1]` и отвергает вырожденные rects; все экраны (`MainMenu`, `Music`, `Battle HUD`, `Placement`, `Tower`, `Sell`, `Ability`, `Inspector`, `ElementChoice`, `Pause`, `Result`) помещаются в safe area без перекрытий и с touch floor `>= 44` на узких/широких/cutout/3-button-nav и планшетных профилях. | `AndroidCompatibilityEditModeTests`; `AndroidBuildTests`; `test_android_export.py`; `Pixel_9a` + `Pixel_Tablet` emulator screenshots |
| `AND2-03` | Lifecycle / Audio | Home/background/resume, lock/unlock, focus loss сохраняют пользовательскую паузу без catch-up ticks/ghost taps; `VeilwardMusicPlayer` замораживает музыку при паузе/фоне, восстанавливается после `OnAudioConfigurationChanged` без дублей и без авто-снятия паузы; `MusicSettingsPanel` сохраняет `AudioPreferences` при `OnApplicationFocus(false)`/`OnApplicationPause(true)`. | `AndroidCompatibilityPlayModeTests`; `BattlePausePlayModeTests`; `MusicIntegrationPlayModeTests`; Emulator/Device lifecycle test |
| `AND2-04` | Saves / Continue / Rollback | Checkpoint на safe boundary, force-stop и перезапуск в Preparation / прерванном Combat (откат к Preparation) / pending & confirmed choice, повторный Continue без duplicate rewards, terminal Victory/Defeat и New Game; offline/airplane mode; corrupt/failed saves через изолированные fixtures без порчи пользовательских сохранений. | `BattleCheckpointPlayModeTests`; `ElementProgressionCheckpointPlayModeTests`; `ProductionUiPlayModeTests`; Emulator force-stop test |
| `AND2-05` | Build & APK Provenance (`0.1.0 vc2`) | Реальная локальная сборка `Scripts/export-android.py --version 0.1.0 --version-code 2`, валидный receipt (`sourceSHA`, `versionCode=2`), `aapt2` (`uses-gl-es=0x30000`, `landscape` без `portrait`, `screenOrientation=6` `sensorLandscape`), `apksigner`, ZIP `arm64-v8a` only, zero unexpected/semantic tracked drift; iOS contract и `test_ios_export.py` без изменений. | `Scripts/export-android.py`; `test_android_export.py`; `test_ios_export.py`; `AndroidBuildTests`; `IosBuildTests` |
| `AND2-06` | Multi-device / Emulator Layout | Проверка актуальной APK `0.1.0 vc2` на Android 15 phone (`Pixel_9a`, `1080×2424`) и tablet (`Pixel_Tablet`, `2560×1600`) emulators в обеих landscape-ориентациях, с явным отделением emulator evidence от physical device PASS. | `Docs/review/ANDROID.2/` screenshots + logs (помечены Emulator) |
| `AND1-08` | Physical Android Smoke (перенесён из ANDROID.1) | Установка и ручной/adb smoke актуальной APK `0.1.0 vc2` на физическом Android (TECNO Spark 40 / `TECNO KM5n`, Android 15, SDK 35): запуск, обе landscape-ориентации, New Game, placement, wave, Pause/Resume, музыка/volume/Mute, Back, safe checkpoint → `force-stop` → Continue без duplicate rewards, проверка фактического Graphics API (`OpenGL ES 3.x`) и 0 crash/exception без публикации serial/account данных. До фактического прогона на текущем build SHA — строго `NOT VERIFIED / BLOCKED`. | `Docs/review/ANDROID.2/validation.md` + `adb` команды и короткий чеклист |

## 4. Затронутые системы, риски и меры контроля

- **Затронутые файлы:** `AndroidBuild.cs`, `Scripts/export-android.py`, `Scripts/tests/test_android_export.py`, `BattlePlacementController.cs`, `BattlePlayerHud.cs`, `BattleHudSafeArea.cs`, `VeilwardMusicPlayer.cs`, `MusicSettingsPanel.cs`, новые тесты `AndroidCompatibilityEditModeTests.cs` / `AndroidCompatibilityPlayModeTests.cs`, документация `Docs/ANDROID2_DEVICE_COMPATIBILITY.md`, `Docs/REGRESSION.md`, `Docs/ROADMAP.md`, `README.md`, `Docs/review/ANDROID.2/`.
- **Риски:**
  - *Регрессия iOS orientation contract (`ProjectBootstrapTests`):* контролируется тем, что `ProjectSettings.asset` не изменяется, а `AndroidBuild.Build()` восстанавливает `defaultInterfaceOrientation` в `finally`.
  - *Регрессия `RegBattle205` (удерживаемый палец во время in-app Pause):* контролируется тем, что `_heldPointers` очищается только в OS callbacks `OnApplicationPause`/`OnApplicationFocus`, а не при ручном `pause.Pause()`.
  - *Изменение UI layout на существующих профилях:* контролируется условием `fit == 1f` при `safeWidth >= 734`, полным прогоном `ProductionUiLayoutTests` и `ProductionUiPlayModeTests`.
  - *Смешение Editor/Emulator и Physical evidence:* строгое раздельное документирование источников, моделей, API level, `versionCode` и exact `sourceSHA`.
  - *Известный music timing flake:* при любом проявлении в PlayMode раскрывать честно без ослабления assertions.
