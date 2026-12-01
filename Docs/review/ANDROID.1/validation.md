# ANDROID.1 — Validation & Evidence Report

- **Задача:** Refs #123, Refs #33
- **Ветка:** `android1-build-foundation`
- **База:** `origin/main` `79932f04304d1b8896cf9bdfdbe6e0e964819398` (merge PR #122)
- **Проверенный code/build SHA:** `fd7e035f5343ea01b4237cd540d0ec72bcae6945`
- **Спецификация:** [ANDROID1_BUILD_FOUNDATION.md](../../ANDROID1_BUILD_FOUNDATION.md)
- **Дата прогона:** 2026-12-01

## 1. Окружение и Toolchain (VERIFIED)

- **Unity Editor:** `6000.3.28f1 (8f082d2fe476)` (arm64 macOS)
- **Render Pipeline:** URP `17.3.0`, Android Quality `Mobile` (`Mobile_RPAsset.asset`)
- **Build Target Capability:** `BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android) == True`; iOS `BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.iOS, BuildTarget.iOS) == True`
- **Android Build Support:** `PlaybackEngines/AndroidPlayer` (Unity `6000.3.28f1`)
- **OpenJDK:** Temurin `17.0.18+8` (`PlaybackEngines/AndroidPlayer/OpenJDK`)
- **Android NDK:** `r27c` (`27.2.12479018`, `PlaybackEngines/AndroidPlayer/NDK`)
- **Android SDK:** `platforms/android-34..37.0`, `build-tools/36.0.0` (`aapt2 2.20-13193326`, `apksigner`), `platform-tools/37.0.1`, `cmake/3.22.1`, `cmdline-tools/16.0`
- **Graphics Baseline (ANDROID.1):** `OpenGLES3` (явный список, `m_Automatic = 0`), без Vulkan-only требований в кастомных URP-шейдерах; обоснование и перенос GPU/thermal matrix в ANDROID.3 зафиксированы в [ANDROID1_BUILD_FOUNDATION.md](../../ANDROID1_BUILD_FOUNDATION.md#обоснование-выбора-graphics-api-baseline-opengles3).

## 2. Реальная сборка Android APK и SDK-аудит (VERIFIED)

Выполнен реальный (не mock) локальный build в существующем checkout без новых worktree/клонов, с переиспользованием `Library`:

```bash
python3 Scripts/export-android.py --version 0.1.0 --version-code 1
```

- **Exit code:** `0`
- **Вывод CLI:**
  ```text
  BUILT: Builds/Android/0.1.0-1/veilward-0.1.0-vc1.apk appId=com.veilward.spiritdefense version=0.1.0(1) sha256=de13161eb84ec45168ff5ba158a17c7a3ce79442d6b668d3e921b3b0dc70434b sourceSHA=fd7e035f5343ea01b4237cd540d0ec72bcae6945
  TRACKED_DRIFT: 5 known Unity derived file(s) modified (not auto-reset; inspect Builds/Android/0.1.0-1/tracked-drift.json and git diff before commit): Assets/Settings/DefaultVolumeProfile.asset, Assets/Settings/Mobile_RPAsset.asset, Assets/Settings/UniversalRenderPipelineGlobalSettings.asset, ProjectSettings/ProjectSettings.asset, ProjectSettings/UnityConnectSettings.asset
  ```
- **Локальный путь APK (ignored):** `Builds/Android/0.1.0-1/veilward-0.1.0-vc1.apk` (в Git не коммитится)
- **Размер APK:** `58,231,417` bytes (~55.5 MB)
- **SHA256 APK:** `de13161eb84ec45168ff5ba158a17c7a3ce79442d6b668d3e921b3b0dc70434b`
- **JSON Receipt:** [veilward-android-build.json](veilward-android-build.json)
  - `applicationId`: `com.veilward.spiritdefense`
  - `version` / `versionCode`: `0.1.0` / `1`
  - `minSdk` / `targetSdk`: `29` / `36`
  - `scriptingBackend`: `IL2CPP`, `abi`: `arm64-v8a` (`ARM64`)
  - `graphicsApis`: `["OpenGLES3"]`
  - `scenes`: `Bootstrap.unity`, `MainMenu.unity`, `Battle.unity`
  - `contentId`: `eight-wave-ability-boss-v2` (`Assets/_Game/Configs/EightWaveAbilityBossV2.asset`)
  - `signingMode`: `debug-local`, `developmentBuild`: `false`
  - `warnings`: `1` (некритичное предупреждение Unity `Diagnostics Data is enabled, and it requires Debug Symbols to be either SymbolTable or Full...` при локальной debug-сборке)
- **SDK Manifest / ABI / Signature Audit:** [apk-audit.json](apk-audit.json)
  - ZIP integrity: `PASS` (`485` entries)
  - Native ABIs: строго `["arm64-v8a"]` (`lib_burst_generated.so`, `libc++_shared.so`, `libgame.so`, `libil2cpp.so`, `libmain.so`, `libunity.so`; без `armeabi-v7a`/`x86`/`x86_64`)
  - `aapt2 dump badging`: `package: name='com.veilward.spiritdefense' versionCode='1' versionName='0.1.0'`, `minSdkVersion:'29'`, `targetSdkVersion:'36'`, `uses-gl-es: '0x30000'`, `android.hardware.screen.landscape`, `launchable-activity: com.unity3d.player.UnityPlayerGameActivity`
  - `apksigner verify`: `Verifies` (`v2`, `Signer #1 certificate DN: C=US, O=Android, CN=Android Debug`)
- **Tracked Drift Audit:** [tracked-drift.json](tracked-drift.json)
  - `unexpectedTrackedFiles`: `[]`
  - `newProjectUntrackedFiles`: `[]`
  - `knownDerivedFiles`: 5 файлов, которые Unity `6000.3.28f1` `BuildPlayer` сериализует на диск (совпадают с `QA.1` revision-2 import-audit: `DefaultVolumeProfile.asset`, `Mobile_RPAsset.asset`, `UniversalRenderPipelineGlobalSettings.asset`, `ProjectSettings.asset`, `UnityConnectSettings.asset`). Авто-сброс не выполнялся (`autoResetPerformed: false`); перед коммитом эти 5 derived-файлов были явно просмотрены и откачены, в PR не включены.

## 3. Quality Gates и тесты (VERIFIED)

Прогнаны на проверенном SHA `fd7e035f5343ea01b4237cd540d0ec72bcae6945` (и повторно после добавления документации/evidence):

| Проверка | Команда | Результат |
|---|---|---|
| Android exporter unit tests (mock Unity + real ZIP/aapt2/apksigner flow) | `python3 Scripts/tests/test_android_export.py -v` | **11 / 11 PASS** (0 failed/skipped) |
| iOS exporter contract tests (не изменён) | `python3 Scripts/tests/test_ios_export.py -v` | **22 / 22 PASS** (0 failed/skipped) |
| Static checks (self-tests + Unity version/packages/.meta/GUID/asmdef) | `./Scripts/run-static-checks.sh` | **38 / 38 self-tests PASS** + **Static Unity checks PASS** |
| Unity EditMode suite (`auto`, открытый Editor) | `./Scripts/run-edit-mode-tests.sh` | **1364 / 1364 PASS** (0 failed, 0 inconclusive, 0 skipped; включая 15 новых `AndroidBuildTests` и `IosBuildTests`) |
| Unity PlayMode suite (`auto`, открытый Editor) | `./Scripts/run-play-mode-tests.sh` | **130 / 130 PASS** (0 failed, 0 inconclusive, 0 skipped)* |
| Whitespace / diff cleanliness | `git diff --check` | **PASS** (exit 0, пустой вывод) |

\* Примечание по `PlayMode`: первый запуск в batch `-nographics` упал с `SIGSEGV` на `Camera.Render()` в `FlameProjectilePlayModeTests.HealthPixels` (тест требует графического контекста); первый запуск в только что открытом неактивном Editor дал 1 timing-ошибку в `MusicIntegrationPlayModeTests.Ar1b02_RealUnityAudioSourceWrapsImportedVorbisAcrossSeamsWithPauseNearSeam` (`last=3816000/3840000`), повторный запуск прошёл **130 / 130 PASS**.

## 4. Разделение VERIFIED vs NOT VERIFIED / BLOCKED

### VERIFIED
- Установка и реальная работа Android toolchain Unity `6000.3.28f1` (`AndroidPlayer`, `OpenJDK 17.0.18+8`, `NDK r27c`, `SDK platforms 34–37`, `build-tools 36.0.0`).
- Android platform contract (`com.veilward.spiritdefense`, `IL2CPP`, `ARM64`, `minSdk 29`, `targetSdk 36`, `OpenGLES3`, landscape, `Game` category, `useCustomKeystore = false`) и неизменность iOS contract.
- Реальная локальная сборка APK `0.1.0` (`versionCode 1`) из существующего checkout без worktree/клонов, с валидным JSON receipt и полным SDK-аудитом (`ZIP`, `arm64-v8a`, `aapt2`, `apksigner`, `SHA256`).
- Полные `test_android_export.py` (11/11), `test_ios_export.py` (22/22), `run-static-checks.sh` (38/38 + project checks), `EditMode` (1364/1364), `PlayMode` (130/130) и `git diff --check`.

### NOT VERIFIED / BLOCKED
- **Physical Android device smoke (`AND1-08`):** физический Android-смартфон (в т.ч. TECNO Spark 40) не был подключён к машине (`adb devices -l` пуст). Установка, запуск, рендер OpenGLES3 на Mali-G52, звук, touch, Pause/Resume и `Continue` после `force-stop` на физическом Android **НЕ подтверждены** и требуют ручного прогона владельцем по инструкции из [ANDROID1_BUILD_FOUNDATION.md §7](../../ANDROID1_BUILD_FOUNDATION.md#7-установка-запуск-и-ручной-smoke-на-физическом-android-adb).
- **ANDROID.2 / ANDROID.3 / ANDROID.4:** полная матрица touch/safe area/lifecycle, сравнение Vulkan vs OpenGLES3, FPS/memory/thermal profiling, signed AAB и Google Play internal/closed testing — отдельные следующие этапы, не входят в ANDROID.1.
- **Release gates:** M0, G2, SFX (`#49`), локализация (`#50`), обучение (`#51`), iOS prerelease QA (`#53/#54/#55`) и публикация остаются открытыми.
