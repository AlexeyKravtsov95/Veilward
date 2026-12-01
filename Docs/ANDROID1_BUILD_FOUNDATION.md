# ANDROID.1 — Build Foundation: первая локальная Android APK

Статус: SPECIFIED; Refs #123, #33. Основа: `origin/main` `79932f04304d1b8896cf9bdfdbe6e0e964819398` (merge PR #122 `audio-rework1b-music-loops`).

## 1. Scope и границы

Цель этапа — воспроизводимая локальная сборка Android APK текущего production vertical slice из единой Unity codebase и документированный ручной smoke на физическом Android-устройстве.

В scope входит:
- проверка и фиксация Android toolchain для Unity `6000.3.28f1` (`Android Build Support`, `Android SDK & NDK Tools` с NDK `r27c`, `OpenJDK 17`);
- перевод Android PlayerSettings с template ID на production contract (`com.veilward.spiritdefense`, IL2CPP/ARM64, landscape, game category, min SDK 29, target SDK 36, единый graphics baseline `OpenGLES3`, versionName `0.1.0` / versionCode `1`, локальная debug-подпись без release keystore);
- сборочный pipeline `Assets/_Game/Scripts/Editor/AndroidBuild.cs` и `Scripts/export-android.py`, работающий в существующем checkout без новых worktree/clone/full copy, с переиспользованием `Library`, сохранением предыдущего успешного output при ошибке, проверкой tracked drift, JSON receipt и проверкой реальной APK через Android SDK tools (`aapt2`, `apksigner`, ZIP/ABI audit);
- regression tests в EditMode (`AndroidBuildTests.cs`) и Python (`Scripts/tests/test_android_export.py`);
- реальная локальная APK-сборка, документация команд `adb install`/`launch`/`logcat` и чеклист ручного smoke для владельца (в том числе на TECNO Spark 40).

Вне scope (не изменяются):
- Domain, баланс, волны (`eight-wave-ability-boss-v2`), art/audio assets, UI redesign, save schema 4, packages (`manifest.json` / `packages-lock.json`), версия Unity;
- iOS application ID, iOS PlayerSettings, Metal, signing и `Scripts/export-ios.py` / `IosBuild.cs`;
- генерация или пересохранение сцен через scene builders;
- GPU profiles/fallback tuning и performance/thermal matrix (отдельный этап **ANDROID.3**);
- полная touch/safe area/lifecycle matrix (отдельный этап **ANDROID.2**);
- signed AAB, Play App Signing, CI delivery, Google Play upload (отдельный этап **ANDROID.4**);
- SFX (`#49`), локализация/обучение (`#50`/`#51`), G2/M0/store-readiness, релиз и self-merge.

## 2. Platform & Graphics Contract

| Параметр | Значение | Основание |
|---|---|---|
| Unity Editor | `6000.3.28f1 (8f082d2fe476)` | Зафиксированная версия проекта (`ProjectVersion.txt`, `unity-project-baseline.json`) |
| Render Pipeline | URP `17.3.0`, Quality `Mobile` (`Mobile_RPAsset.asset`) | Единый мобильный профиль проекта (`m_PerPlatformDefaultQuality.Android = 0`) |
| Application ID (Android) | `com.veilward.spiritdefense` | Замена template ID `com.UnityTechnologies.com.unity.template.urpblank` |
| Application ID (iOS) | `com.veilward.spiritdefense` (без изменений) | Сохранение iOS-контракта |
| Scripting Backend | `IL2CPP` | Обязательно для ARM64 и production-сборок |
| Target Architecture / ABI | `ARM64` (`arm64-v8a`) | 64-bit mobile baseline |
| Min SDK | `29` (Android 10) | Современный Android baseline, поддерживается Unity `6000.3.28f1` (`AndroidApiLevel29`) |
| Target SDK | `36` (Android 16) | Соответствует обязательному требованию Google Play (с 31.08.2026 новые приложения и обновления обязаны таргетировать API 36) и поддерживается Unity `6000.3.28f1` (`AndroidApiLevel36`) |
| Orientation | Landscape (`LandscapeLeft` / `LandscapeRight`, Portrait отключён) | Единый mobile landscape контракт GDD |
| App Category | `Game` (`AndroidIsGame = 1`, `androidAppCategory = Game`) | Игровой профиль ОС |
| Version / VersionCode | `0.1.0` / `1` (явные аргументы CLI) | Без автоинкремента и скрытых timestamp |
| Graphics API (ANDROID.1) | **`OpenGLES3`** (`m_Automatic = 0`) | Единый предсказуемый baseline для первой APK (обоснование ниже) |
| Signing (ANDROID.1) | Debug/development signing локально (`useCustomKeystore = 0`) | Без release keystore, паролей и credentials в Git |
| Build Scenes | `Bootstrap.unity → MainMenu.unity → Battle.unity` | Точный порядок production vertical slice |
| Production Scenario | `Assets/_Game/Configs/EightWaveAbilityBossV2.asset` (`eight-wave-ability-boss-v2`) | Все принятые art/audio/UI/gameplay/save contracts |

### Обоснование выбора Graphics API baseline (`OpenGLES3`)
1. Все четыре кастомных URP-шейдера проекта (`InkBattleSprite.shader`, `TowerOcclusionMask.shader`, `ShadeOcclusion.shader`, `FlameImpulse.shader`) написаны на стандартном URP HLSL (`Core.hlsl`, `TEXTURE2D`/`SAMPLER`, stencil `Ref 64`) и не требуют Vulkan-only расширений или compute shaders.
2. Первое физическое устройство владельца — **TECNO Spark 40** (MediaTek Helio G81, GPU **ARM Mali-G52 MC2**, Android 15). OpenGL ES 3.2 поддерживается аппаратно и даёт наиболее стабильную работу stencil/render-pass pipeline в URP 17.3.0 на бюджетных Mali-драйверах, где Vulkan-драйверы чаще требуют device allow/deny-профилирования.
3. Выбор единого API (`OpenGLES3`) устраняет неоднозначность на стартовом smoke. Исследование Vulkan, сравнение FPS/frame pacing/thermal и настройка Vulkan allow/deny fallback-матрицы вынесены в **ANDROID.3**.

## 3. Acceptance Criteria

1. **Toolchain verified:** для Unity `6000.3.28f1` подтверждены реальные пути `AndroidPlayer`, `OpenJDK`, `SDK` (включая `platforms/android-36`, `build-tools/36.0.0`, `platform-tools`), `NDK` (`r27c`) и `BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android) == true`.
2. **Platform contract enforced:** `ProjectSettings.asset` и `AndroidBuild.ValidateProject()` закрепляют `com.veilward.spiritdefense`, `IL2CPP`, `ARM64`, `minSdk 29`, `targetSdk 36`, `OpenGLES3`, landscape, game category, `useCustomKeystore = false`, сцены `Bootstrap → MainMenu → Battle` и сценарий `eight-wave-ability-boss-v2`. Контракт iOS (`com.veilward.spiritdefense`, `iOS 17.0`, `IL2CPP`, `Metal`, пустые signing/team) не изменён.
3. **Reproducible CLI pipeline in existing checkout:** `Scripts/export-android.py --version <major.minor.patch> --version-code <1..999999999>` работает в существующем checkout без новых worktree/clone/full project copy, переиспользует `Library`, отклоняет открытый Editor, грязные tracked-файлы, pre-existing untracked и build-relevant ignored файлы внутри `Assets`/`Packages`/`ProjectSettings`, symlink-пути и параллельный запуск (сохраняя посторонние пользовательские файлы вне этих каталогов), проверяет неизменность `HEAD` и tracked inventory до/после сборки, восстанавливает временные настройки в `finally` и сохраняет output в ignored `Builds/Android/<version>-<versionCode>/`.
4. **Artifact & receipt integrity:** успешная сборка выпускает APK, `veilward-android-build.json` (source SHA, version/versionCode, app ID, Unity version, min/target SDK, ABI/backend, scenes/content, graphics API, warnings, APK SHA256 и размер) и `apk-audit.json` (независимая проверка ZIP, `lib/arm64-v8a/libil2cpp.so` и `libunity.so` без лишних ABI, `aapt2 dump badging` включая `uses-gl-es: '0x30000'` и `android.hardware.screen.landscape` без `portrait`, `apksigner verify`). Любой отказ Unity, неожиданный/semantic tracked drift, невалидный receipt или дефект APK завершает команду nonzero и не заменяет предыдущий успешный output.
5. **Regression tests & quality gates:** зелёные `Scripts/tests/test_android_export.py`, `Scripts/tests/test_ios_export.py`, `./Scripts/run-static-checks.sh`, `EditMode` (включая `AndroidBuildTests` и `IosBuildTests`), `PlayMode`, `git diff --check`.
6. **Real APK build & honest VERIFIED/NOT VERIFIED split:** собрана реальная APK (`0.1.0` / `1`), выполнен аудит артефакта; при отсутствии подключённого физического Android-устройства сборка и аудит помечаются **VERIFIED**, а physical device smoke — **NOT VERIFIED / BLOCKED** с готовыми командами и чеклистом для владельца.

## 4. Риски и меры контроля

- **Автоматическая пересириализация / tracked drift при сборке в существующем checkout:** `export-android.py` снимает `HEAD`, полный tracked inventory + SHA256 и список untracked / build-relevant ignored файлов внутри `Assets`/`Packages`/`ProjectSettings` до и после Unity. Любое изменение `HEAD`, tracked inventory, появление новых untracked/ignored файлов в проектных каталогах, любой неожиданный tracked-файл или **semantic drift** внутри 5 allowlist-файлов (например изменение `PlayerSettings` вне `Android m_BuildTargetBatching`, включение `UnityAnalyticsSettings`, изменение `m_RenderScale`/`m_ShadowDistance` в `Mobile_RPAsset`, изменение значений `DefaultVolumeProfile` или неизвестные `rid`/`m_RenderingLayerNames` в `UniversalRenderPipelineGlobalSettings`) всегда завершают сборку ошибкой (nonzero) без авто-сброса и с сохранением предыдущей успешной APK. В строгом режиме `--tracked-drift-policy=fail` сборку валит любой tracked drift. В режиме по умолчанию `--tracked-drift-policy=report-derived` допускается только строго провалидированная служебная пересириализация 5 известных derived-файлов Unity `6000.3.28f1` `BuildPlayer` (совпадают с `QA.1` revision-2: `DefaultVolumeProfile.asset`, `Mobile_RPAsset.asset`, `UniversalRenderPipelineGlobalSettings.asset`, `ProjectSettings.asset`, `UnityConnectSettings.asset`): они **не сбрасываются и не скрываются**, а фиксируются с точными SHA256 и полным патчем в `tracked-drift.json` / `tracked-drift.patch` (безопасный diff прикладывается в `Docs/review/ANDROID.1/tracked-drift.patch`) для явного просмотра и ручного отката перед коммитом.
- **Конфликт с открытым Editor / параллельными сборками:** проверяются `Library/Pipeline/.unity-pipeline-port`, `Temp/UnityLockfile` и эксклюзивная блокировка `Builds/Android/.export-lock`.
- **Несовместимость системного NDK (r28c) с Unity 6000.3.28f1 (требуется r27c):** preflight проверяет наличие встроенного Android SDK/NDK/OpenJDK выбранного Editor.
- **Ограничения host-тестов:** Python mock-тесты и Editor EditMode/PlayMode тесты не доказывают успешную компиляцию IL2CPP/ARM64/Gradle и runtime на физическом Android — для этого обязательны реальная сборка APK и ручной smoke на устройстве.
- **Утечка секретов / бинарных артефактов:** `Builds/` в `.gitignore`, `useCustomKeystore = 0`, локальные логи (`Unity-export.log`, `last-export.log`) не коммитятся, в tracked evidence не попадают серийные номера устройств, приватные пути и бинарные APK.

## 5. Regression Scenarios (`AND1-01…AND1-08`)

См. также сводную запись в `Docs/REGRESSION.md`:

- **AND1-01 (Invalid version / versionCode):** неверные `version` или `versionCode` (`0`, `01`, отрицательные, переполнение, path traversal, неверный формат `major.minor.patch`) отклоняются до запуска Unity и без изменения `Builds/Android` или исходников.
- **AND1-02 (Missing Android module / toolchain / open Editor / dirty tracked / symlinks / lock):** отсутствие `AndroidPlayer`/SDK/NDK/OpenJDK, открытый Unity Editor (`Library/Pipeline/.unity-pipeline-port` или `Temp/UnityLockfile`), изменённые tracked-файлы, symlink в `Builds`/`Builds/Android`/target или занятый `.export-lock` отклоняются nonzero до запуска Unity. При этом посторонние untracked-файлы вне `Assets`/`Packages`/`ProjectSettings` (например личные заметки владельца в корне checkout) не удаляются и не модифицируются.
- **AND1-03 (Failure & output preservation):** падение Unity, exit 0 без APK/receipt, невалидный JSON receipt, несовпадение `sourceSHA`/`version`/`versionCode`/`applicationId`/`minSdk`/`targetSdk`/`abi`/`graphicsApis`/`scenes`/`contentId`/`apkSha256`, а также провал `aapt2`/`apksigner`/ZIP-проверки дают nonzero и **не заменяют** предыдущий успешный output. Публикация `last-export.log` выполняется атомарно через `os.replace` без записи по symlink target.
- **AND1-04 (Tracked drift detection & temporary settings restoration):** изменение любого tracked-файла во время Unity-запуска фиксируется в диагностическом отчёте drift, завершает run ошибкой (nonzero) без сброса файлов и без публикации output. Временные `PlayerSettings`/`EditorUserBuildSettings` в `AndroidBuild.Export()` восстанавливаются в `finally`.
- **AND1-05 (Production scenes, content & Android baseline contract in Editor):** `AndroidBuildTests` в EditMode проверяет точную версию Unity (`6000.3.28f1`), порядок сцен `Bootstrap → MainMenu → Battle`, сохранённый сценарий `EightWaveAbilityBossV2.asset` (`eight-wave-ability-boss-v2`), валидность `MainMenu`/`Battle`, Android appId `com.veilward.spiritdefense`, `IL2CPP`, `ARM64`, `minSdk 29`, `targetSdk 36`, `OpenGLES3`, landscape, game category и отсутствие custom keystore.
- **AND1-06 (iOS contract unchanged):** `AndroidBuildTests` и `IosBuildTests` подтверждают сохранность iOS application ID (`com.veilward.spiritdefense`), `iOS 17.0`, `IL2CPP`, `Metal`, пустых team/signing полей и неизменность `Scripts/export-ios.py` (`test_ios_export.py`).
- **AND1-07 (Real APK artifact & SDK manifest/ABI audit):** реальный прогон `Scripts/export-android.py --version 0.1.0 --version-code 1` в существующем checkout выпускает APK и receipt без tracked drift; независимый аудит (`aapt2 dump badging`, `apksigner verify`, проверка ZIP) подтверждает `com.veilward.spiritdefense`, `versionName=0.1.0`, `versionCode=1`, `minSdk=29`, `targetSdk=36`, единственный ABI `arm64-v8a` (`libil2cpp.so` + `libunity.so`), валидную debug-подпись и точный SHA256.
- **AND1-08 (Physical Android smoke — ручной gate владельца):** установка и запуск APK на физическом Android (например TECNO Spark 40): `Bootstrap → MainMenu`, `New Game → FLAME` (или `GALE`), размещение башни, `Start Wave`, `Pause/Resume`, музыка/громкость/Mute, сохранение safe checkpoint → закрытие приложения (force stop / swipe away) → повторный запуск → `Continue` без дублирования наград, отсутствие crash/ANR. Фиксируются модель устройства, версия Android, фактический Graphics API и build SHA (без публикации serial/device IDs).

## 6. Инструкция локальной сборки

Из корня checkout при **закрытом Unity Editor** и чистых tracked-файлах (`git status --untracked-files=no`):

```bash
set -euo pipefail
python3 Scripts/tests/test_android_export.py
python3 Scripts/tests/test_ios_export.py
./Scripts/run-static-checks.sh
./Scripts/run-edit-mode-tests.sh
./Scripts/run-play-mode-tests.sh

# Сборка production Android APK (первый кандидат 0.1.0 / versionCode 1)
python3 Scripts/export-android.py --version 0.1.0 --version-code 1
git diff --exit-code
git diff --check
```

Результат сохраняется в ignored-каталоге:
- APK: `Builds/Android/0.1.0-1/veilward-0.1.0-vc1.apk`
- Receipt: `Builds/Android/0.1.0-1/veilward-android-build.json`
- SDK/manifest/ABI audit: `Builds/Android/0.1.0-1/apk-audit.json`
- Лог Unity: `Builds/Android/0.1.0-1/Unity-export.log` (и копия последней попытки в `Builds/Android/last-export.log`)

## 7. Установка, запуск и ручной smoke на физическом Android (`adb`)

Подключить Android-устройство по USB с включённой **Отладкой по USB (USB Debugging)** (например, TECNO Spark 40), подтвердить RSA-запрос на экране телефона:

```bash
set -euo pipefail
APK_PATH="$PWD/Builds/Android/0.1.0-1/veilward-0.1.0-vc1.apk"
APP_ID="com.veilward.spiritdefense"

# 1. Проверить подключение устройства (serial/device ID не публиковать в Git/PR!)
adb devices -l

# 2. Снять безопасные метаданные устройства (модель, Android версия)
adb shell getprop ro.product.manufacturer
adb shell getprop ro.product.model
adb shell getprop ro.build.version.release
adb shell getprop ro.build.version.sdk

# 3. Установить APK (без удаления данных при переустановке: -r)
adb install -r "$APK_PATH"

# 4. Очистить буфер logcat и запустить приложение
adb logcat -c
adb shell monkey -p "$APP_ID" -c android.intent.category.LAUNCHER 1

# 5. В отдельном терминале собрать logcat (Unity + crash/fatal) в ignored каталог
adb logcat -v time Unity:V AndroidRuntime:E CRASH:E '*:S' > Builds/Android/0.1.0-1/device-logcat-private.txt
```

### Чеклист ручного smoke (`AND1-08`)
1. **Запуск:** приложение открывается в landscape, проходит `Bootstrap → MainMenu`, экран не обрезан и не падает.
2. **Музыка / настройки в MainMenu:** слышна музыка меню; открыть настройки музыки, изменить громкость, проверить Mute/Unmute.
3. **New Game и выбор стихии:** нажать `New Game`, выбрать `FLAME` (или `GALE`), подтвердить.
4. **Строительство и бой:** выбрать свободную строительную клетку, поставить башню (превью + Confirm), нажать `Start Wave`, убедиться, что враги идут, башня стреляет, рендер (чернильные башни, враги, VFX, HUD) без визуального краша.
5. **Pause / Resume и музыка:** нажать Pause (музыка и симуляция замирают), проверить громкость/Mute в Pause Dialog, нажать Resume (бой и музыка продолжаются без рывка).
6. **Safe checkpoint → terminate → Continue:** дождаться завершения волны (или в Preparation после постройки башни зафиксировать wave/Gold/HP/башни), принудительно закрыть приложение:
   ```bash
   adb shell am force-stop com.veilward.spiritdefense
   ```
   Запустить снова (`adb shell monkey -p com.veilward.spiritdefense -c android.intent.category.LAUNCHER 1`), нажать `Continue` в `MainMenu` и убедиться, что восстановлены те же wave/Gold/HP/башни без дублирования наград.
7. **Графика и ошибки:** в `Builds/Android/0.1.0-1/device-logcat-private.txt` проверить фактический Graphics API (строка `OpenGL ES 3.x` от Unity) и отсутствие `Exception` / `FATAL EXCEPTION` / crash. При переносе логов или скриншотов в PR удалить любые серийные номера устройств и приватные пути.
