# VEILWARD — Development Roadmap v0.1

## BALANCE.1 · Предрелизный плейтест

[Кандидат с 91 волной](review/BALANCE.1/campaign/README.md). На чистом профиле записать первую попытку в Святилище и число попыток до 3★. Ориентир — победа с первой и 3★ за 1–3 осмысленные попытки. Отдельно наблюдать выбор позиции перед Роем в Архиве, длительность его волн и прохождение финала без подсказок о Печати. Пройти на физических устройствах вместе с общим предрелизным тестом.

## P0 перед Closed Testing · HYBRID.3

[Благословения и обучение](HYBRID_3.md) · [Баланс десяти карт](review/HYBRID.3/BALANCE.md) · [Доказательства и ограничения](review/HYBRID.3/README.md). После принятия и слияния заморозить функциональность до отзывов игроков.

До Android RC запланированы три этапа оформления при замороженных механиках. Проверки маршрутов, площадок и съёмку используем повторно.

1. [MAP.REWORK.1](MAP_REWORK_1.md) — Святилище, Мост между островами и Сад ветров. Обсерватория остаётся эталоном.
2. [MAP.REWORK.2](MAP_REWORK_2.md) — Туманные террасы, Лунные руины и Грозовой перевал.
3. [MAP.REWORK.3](MAP_REWORK_3.md) — Затопленный архив, Алые врата и Последняя печать.

Следующий отдельный этап ANDROID.CLOSED.RC.1 включает чистую Android-сборку, обновление и чистый профиль, TECNO и Honor Pad X8a, стресс-тест, устранение блокеров и подготовку AAB. На тестировании измерить число попыток до 20/20 в Святилище, понятность выбора и расхода перед боссом, сложность Архива и Алых врат.

## P0 перед Closed Testing · HYBRID.2

[Четыре пути развития Пламени](HYBRID_2.md), шесть новых стадий Ink, полёт и попадание четырёх гибридов, версия правил для десяти миссий. Этап передан на ревью. [Play Mode, видео и тесты](review/HYBRID.2/README.md) · [Сравнение с #194](review/HYBRID.2/BALANCE.md).

## HYBRID.1 · PR #194

[Эволюция Steam и Storm](HYBRID_1.md), четыре основы со старта, панель EN/RU и баланс Святилища v5 вошли в #194. [Замеры и кадры](review/HYBRID.1/README.md).

02.12.2026 — **ART.REWORK.2b (Review PR до приёмки игрового поля и physical проверки TECNO Spark 40; `BALANCE.1` стартует после приёмки).** В `Battle.unity` и `BattleSceneBuilder` реализован утверждённый гибрид A + спокойный фон B из PR #130: широкая рисованная 2.5D-диорама острова, камера A (`orthoSize = 5.45`, адаптация `BattleCameraFraming` при `aspect < 1.65`), низкоконтрастный 3-слойный фон B и компактное Сердце Печати (`SealHeartView` на `(5,2)`) со спокойным свечением и коротким импульсом при реальной потере `BaseHealth` (с проверкой `Pause`/`Continue`/`New Game`). Сохранены 12×8, 81 строительная / 15 заблокированных клеток, баланс, schema 4, Mobile URP и 6 принятых Ink-семейств. Зазор `Start Wave ↔ Сердце` по всем 10 профилям составляет в idle/leak от `+38.3/+38.8 px` bbox (`+58…+61 px` по PNG на нативном 20:9 `1600×720`) до `+87.3/+88.3 px` bbox (`+132 px` PNG на `2560×1600` с `48 px` top bar) и `+236.2/+237.1 px` (`2048×1536`) при требовании `≥ 15 px`. Gates: Static 38/38 + project checks, `test_android_export.py` 12/12, EditMode 1390/1390, PlayMode 137/137, `git diff --check` PASS, 9 реальных GameView-кадров (Preparation и плотный бой с `Shade` + `Rift Warden`), локальная Android APK `0.1.0` (`versionCode 3`). **NOT VERIFIED / BLOCKED:** ручная проверка APK на физическом TECNO Spark 40 и iPhone QA (`#53/#54/#55`). [Спецификация](ART_REWORK_2B_BATTLEFIELD.md) · [Evidence и замеры](review/ART.REWORK.2b/validation.md).

02.12.2026 — **ANDROID.2 / #127 (Review PR #128 до physical gate `AND1-08`; issue #127 остаётся OPEN).** Проведён baseline audit и live-воспроизведение на Android 15 emulator (`Pixel_9a`). Устранены 5 подтверждённых дефектов совместимости без изменения Domain/баланса/schema 4/арта/музыки/Unity/packages/iOS: (1) двойная landscape-ориентация (`AndroidBuild` генерирует `userLandscape=11`, `BootstrapLoader.ConfigureAndroidDualLandscape` включает runtime Android `AutoRotation` для `LandscapeLeft`/`LandscapeRight`, `export-android.py` аудирует `screenOrientation in (6, 11)` при `portrait=false`); (2) очистка залипших `_heldPointers` при `OnApplicationPause`/`OnApplicationFocus` в `BattlePlacementController` без регрессии `RegBattle205`; (3) полная политика системного Back в `MainMenu` и `Battle` (включая `ElementChoice` → сброс preview → `Pause`, `Result` no-op); (4) clamping `[0,1]` в `BattleHudSafeArea` и адаптивный fit-scale для `Placement Panel` на узких Android с cutout + 3-button nav (`fit == 1f` на прежних профилях); (5) восстановление `VeilwardMusicPlayer` после `AudioSettings.OnAudioConfigurationChanged` (включая цикл `Pause → OnAudioConfigurationChanged → Resume`) и flush `MusicSettingsPanel` при `OnApplicationFocus(false)`. Собрана и провалидирована новая локальная APK `0.1.0` (`versionCode 2`, `Builds/Android/0.1.0-2/veilward-0.1.0-vc2.apk`, `sourceSHA 317e0080`, `arm64-v8a`, `58.2 MB`), проверена на Android 15 phone (`Pixel_9a`, обе landscape-ориентации, Back, Home→Resume, `force-stop`→Continue) и tablet (`Pixel_Tablet`, `2560×1600`) emulators. Gates на tested SHA `50c2fe1a`: `test_android_export.py` 12/12, `test_ios_export.py` 22/22, Static 38/38 + project checks, EditMode 1371/1371, полный графический PlayMode 134/134 (0 failed/skipped/inconclusive, без music timing flake), `git diff --check` PASS. **NOT VERIFIED / BLOCKED:** physical Android smoke `AND1-08` (TECNO Spark 40) и Android-native audio-route hardware ожидают подтверждения владельцем. [Спецификация](ANDROID2_DEVICE_COMPATIBILITY.md) · [Evidence, emulator-кадры и adb-чеклист](review/ANDROID.2/validation.md). Следующий приоритет после подтверждения ANDROID.2: **BALANCE.1 (#126)**, затем **GAMEPLAY.1 (#125)**, далее **ANDROID.3**; `#53/#54/#55`, `#49/#50/#51/#100`, G2/M0/release остаются открытыми.

01.12.2026 — **ANDROID.1 / #123 (Review до owner merge; приоритет Android-first согласован владельцем 01.12.2026, iOS support сохраняется).** Настроен Android platform contract (`com.veilward.spiritdefense`, `IL2CPP/ARM64`, `minSdk 29`, `targetSdk 36`, landscape, `Game`, graphics baseline `OpenGLES3`, локальная debug-подпись без release keystore) и pipeline `AndroidBuild.cs` + `Scripts/export-android.py` в существующем checkout без новых worktree (с контролем source provenance, пофайловым semantic-валидатором 5 derived-файлов и строгим `aapt2`/`apksigner`/ZIP-аудитом GLES3/landscape/ABI). Собрана и провалидирована реальная APK `0.1.0` (`versionCode 1`, `Builds/Android/0.1.0-1/veilward-0.1.0-vc1.apk`, `arm64-v8a`, `58.2 MB`, `sourceSHA dcdd9904`). Gates: `test_android_export.py` 12/12, `test_ios_export.py` 22/22, Static 38/38 + project checks, EditMode 1364/1364, PlayMode 130/130, `git diff --check` PASS. **NOT VERIFIED / BLOCKED:** physical Android smoke (`AND1-08`, включая TECNO Spark 40) ожидает ручной проверки владельцем (устройство не подключено). [Спецификация и adb-инструкция](ANDROID1_BUILD_FOUNDATION.md) · [Evidence и полный derived diff](review/ANDROID.1/validation.md). Следующие отдельные этапы: **ANDROID.2** (Device Compatibility), **ANDROID.3** (Performance & Graphics), **ANDROID.4** (signed AAB / Google Play testing). iOS support, `#49`/`#50`/`#51`/`#100`, prerelease QA `#53/#54/#55`, M0/G2 и release остаются открытыми.

01.12.2026 — AUDIO.REWORK.1b / #121 (Review до owner merge). Полные бесшовные циклы Menu («Святилище под луной», 32 такта ≈77.84 с) и Combat («Стражи четырёх печатей», 44 такта = 80.00 с) на круговом C++17 синтезе (`LOOP_MODE 1`, `Vorbis Streaming` q=0.78), единый `VeilwardMusicPlayer` (≤2 источника, `Veilward.mixer` `Master/Music`), `Pause`/background/`2x`/`Result` ducking и компактные настройки Music/Mute в `MainMenu` и `Pause` (отдельно от `WaveCheckpointEnvelope`). Static 38/38, EditMode 1349/1349, PlayMode 127/127, read-only verifier + 4/4 tests, реальные 2-seam захваты и непрерывное Editor-видео со звуком `AudioRenderer` (Quality `Mobile` / `Mobile_RPAsset`, 0 console errors). [Спецификация](AUDIO_REWORK_1B_MUSIC_LOOPS.md) · [Evidence](review/AUDIO.REWORK.1b/README.md). Остаток `#49` (SFX/events/voice priority/music+SFX mix), `#50`, `#51`, `#100` и Device Deferred QA `#53/#54/#55` отдельно.

30.11.2026 — ART.REWORK.1e / #117 (Review до owner merge). Рисованный STORM L1–L3 («Чернила и фонари») с выразительным небесным Грозовым карпом над водно-каменным водоворотом и открытым грозовым венцом, завершающий набор всех 6 семейств башен, слоистой анимацией `InkStormView`, общим основанием и сохранённым `HybridProjectilePool`/Storm `Intrinsic`+`StatusPair` цепной атрибуцией. Кадры (включая полную 6-family линейку) и видео сняты в профиле `Mobile` (`Mobile_RPAsset.asset`). [Спецификация](ART_REWORK_1E_STORM.md) · [Evidence](review/ART.REWORK.1e/README.md). Device Deferred QA #53/#54/#55; враги #46, музыка #49, локализация #50, обучение #51, родители #44/#100 отдельно.

30.11.2026 — ART.REWORK.1d / #115 (Review до owner merge). Рисованный STEAM L1–L3 («Чернила и фонари») с выразительной стоящей Туманной лисицей у открытой ритуальной чаши пара, слоистой анимацией `InkSteamView`, общим основанием и сохранённым `HybridProjectilePool`/Steam `Intrinsic`+`StatusPair` атрибуцией. Кадры и видео сняты в профиле `Mobile` (`Mobile_RPAsset.asset`). [Спецификация](ART_REWORK_1D_STEAM.md) · [Evidence](review/ART.REWORK.1d/README.md). Device Deferred QA #53/#54/#55; STORM, музыка #49, родители #44/#100 отдельно.

29.11.2026 — ART.REWORK.1c / #113 (Review до owner merge). Рисованный STONE L1–L3 («Чернила и фонари») с тяжёлым духом-хранителем расколотой каменной печати и низким монолитным святилищем, слоистой анимацией `InkStoneView`, общим основанием и сохранённым STONE projectile/Crack/реакциями. [Спецификация](ART_REWORK_1C_STONE.md) · [Evidence](review/ART.REWORK.1c/README.md). Device Deferred QA #53/#54/#55; STEAM/STORM, музыка #49, родители #44/#100 отдельно.

29.11.2026 — ART.REWORK.1b / #111 (Review до owner merge). Рисованный GALE L1–L3 («Чернила и фонари») с выразительным крылатым духом ветра и святилищем бумажных печатей, слоистой анимацией `InkGaleView`, общим основанием и сохранённым GALE projectile/Gust/реакциями. [Спецификация](ART_REWORK_1B_GALE.md) · [Evidence](review/ART.REWORK.1b/README.md). Device Deferred QA #53/#54/#55; STONE/STEAM/STORM, музыка #49, родители #44/#100 отдельно.

29.11.2026 — ART.REWORK.1a / #109 (Review до owner merge). Рисованный TIDE L1–L3 («Чернила и фонари») с выразительным духом-хранителем и звонницей, слоистой анимацией `InkTideView`, общим основанием и сохранённым TIDE projectile/Wet. Static 38/38, EditMode 1330/1330, PlayMode 114/114, GameView PNG/видео и read-only verifier готовы. [Спецификация](ART_REWORK_1A_TIDE.md) · [Evidence](review/ART.REWORK.1a/README.md). Device Deferred QA #53/#54/#55; GALE/STONE/STEAM/STORM, музыка #49, родители #44/#100 отдельно.

24.11.2026 — VFX.1d / #93. Печать, сигналы Стража и общая Editor-приёмка VFX.1. Parent #47 принят на 3/4. Следующая отдельная задача — #48 UI. Физический iPhone запланирован в QA #53/#54/#55. [Спецификация](VFX1D_RIFT_SEAL_BOSS.md) · [Сводка VFX.1](review/VFX.1d/README.md).

24.11.2026 — VFX.1c / #92. Две production атаки гибридов и причинные Steam/Storm reactions приняты в PR #96. [Спецификация](VFX1C_HYBRID_REACTIONS.md) · [Editor evidence](review/VFX.1c/README.md).

24.11.2026 — VFX.1b/#91 от merge94:3basic attacks+4status cues, [spec/regressions](VFX1B_BASIC_SHOTS_STATUS.md). Editor/source/Battle gates и independent review — Docs/review/VFX.1b; Review до owner merge. Parent47 остаётся1/4 до принятия полного пакета;#92/#93/G2/M0/release отдельно, Device Deferred QA53/54/55.

23.11.2026 — VFX.1a/#90 от merge89: production FLAME projectile/pool/pause/Continue, [spec/regressions](VFX1A_FLAME_PROJECTILE.md). Editor scope реализован: Static38/Edit1252/Play96, [production Update evidence](review/VFX.1a/README.md), Review до owner merge; parent47 остаётся0/4 до первого owner merge. Device Deferred QA53/54/55; остальные VFX/review/merge/release отдельно.


23.11.2026 — ART.5 / #46 в работе после merge88/ART4: Shade+rift-warden и production animation/lifetime/occlusion. [Spec](ART5_ENEMIES.md); full Editor/source/Battle acceptance и independent review до owner merge. Device Deferred to prerelease QA #53/#54/#55.


**23.11.2026 — ART.4/#45: Review до owner merge.** Production первая Battle-карта оформлена отдельным static environment kit при прежних gameplay geometry/camera/save contracts. [Spec/REG](ART4_PRODUCTION_MAP.md), [Editor/source/Battle evidence и ограничения](review/ART.4/validation.md). Зависимости ART3/#44 и STORM/#86 Done после merge87 (`80d453f`,6семейств/18моделей). Device Deferred to prerelease QA #53/#54/#55. #46 enemies/#47 VFX/#48 UI/G2 и M0/release остаются отдельно; self-merge/release не выполняются. Нижние записи сохраняют исторические итоги прежних пакетов.

22.11.2026 / #84: STEAM L1–L3 «Туманная лисица» реализуется на базе принятого PR83/STONE; [ART3e](ART3E_STEAM_LEVELS.md). Общий binding пяти семейств, законный hybrid/earned498 flow и Editor/source proof; итоговые gates/review/owner merge фиксируются в новом evidence. Parent44/STORM остаются открыты. Device Deferred53/54/55; текущий checkout, без новых worktrees/clones.

21.11.2026 / #80: после owner merge PR79 следующая третья линейка — GALE L1–L3, общий binding трёх семейств и Editor/source proof. [ART3c](ART3C_GALE_LEVELS.md). Parent #44 остаётся открытым: STONE/STEAM/STORM отдельно. Device Deferred до prerelease #53/#54/#55; завершение implementation определяется review/owner merge.

20.11.2026 / #78: ART.3a FLAME принята владельцем merge PR77; ART.3b добавляет только TIDE L1–L3. Следующие ART/VFX/UI/аудио/обучающие пакеты проходят Editor/Play Mode/source/import/roundtrip и независимое review, а physical iPhone video/performance/readability отложены до общей prerelease QA #53/#54/#55. Отсутствие per-family device proof само по себе не блокирует приёмку/закрытие завершённого Editor scope. Родитель #44, остальные семейства, G2 и release остаются отдельными gates; старые записи ниже — исторические статусы.

**Planning assumption:** один сильный AI-разработчик (Kimi K3.1) + человек, который утверждает продуктовые решения и проводит device-тесты + GPT-6 как независимый ревьювер. Оценка 16–24 недели до первой товарной версии при готовности ассетов; с нуля до polished premium-визуала может занять дольше. Это не обязательства по срокам.

## Decisions / Gates

- **G0 / Concept lock:** утверждены core loop, формат iOS, 4 стихии, фиксированные маршруты, art direction, non-goals.
- **G1 / Technically playable:** можно поставить башню, запустить волну, выиграть/проиграть, обойтись без ручных изменений Scene после сборки.
- **G2 / Fun gate:** в вертикальном срезе реакции понятны, есть не менее 2 жизнеспособных способов победы; наблюдаем минимум 5 внешних плейтестов.
- **G3 / Content complete:** 3 карты, все 10 башен, 15 волн, tutorial, сохранение, настройка сложности.
- **G4 / Release readiness:** реальные устройства, тестирование IAP (если включено), App Store requirements, тест сборки/TestFlight.

## Phase 0 — Foundation (1 неделя)

**P0.1:** Unity 6.3 LTS project / URP / iOS, gitignore, meta visible, assembly definitions, bootstrap/menu/battle scenes, первые EditMode smoke tests и инструкции локального запуска. **P0.2:** чистый C# domain foundation, config IDs, инварианты моделей, контракт фиксированного шага 30 Hz и Domain EditMode tests; полноценный gameplay не входит. **P0.3:** CI Editor tests, build instructions, reproducibility. **Deliverable:** empty Battle scene runs in Editor and on iPhone.

## Phase 1 — Core TD (2–3 недели)

**P1.1:** fixed-path enemies + health/leaks. **P1.2:** grid and placement validation. **P1.3:** targeting and ranged attacks (one dummy tower). **P1.4:** waves, gold, sell, upgrade, win/lose. **P1.5:** pause/background checkpoint. **Deliverable:** playable graybox 8-wave match.

**P1.4 status:** P1.4a Multi-Wave Lifecycle & Rewards, P1.4b Tower Economy и P1.4c Gameplay Validation & Balance Baseline завершены. PR #10 (`dc17cca`) merged в `main` 2026-11-10. Финальные локальные gates P1.4c: static 38/38, EditMode 208/208, PlayMode 3/3, `git diff --check` PASS; сохранены deterministic replay evidence и десять Play Mode кадров 1600×900.

**P1.5a status:** Pause & Background завершён и прошёл независимое review. PR #11 (`786095d`) merged в `main` 2026-11-11. Добавлены latched manual/lifecycle pause, frozen fixed-step simulation без catch-up, blocked commands/UI, pending-action cleanup, modal Resume и frozen beams. Локальные gates: static 38/38, EditMode 221/221, PlayMode 9/9; три кадра 1600×900 и scenario Console report с 0 errors находятся в `Docs/review/P1.5a/`. Physical iPhone background/focus, built-player touch, safe area, Simulator, signing и Unity CI остаются NOT VERIFIED / BLOCKED и не заменяются Editor evidence.

**P1.5b status:** Wave Checkpoint & Continue завершён и прошёл независимое review. PR #12 (`72591db`) merged в `main` 2026-11-13. Версионированный JSON checkpoint сохраняет Preparation/WaveComplete/Victory/Defeat с атомарной заменой и validated backup; прерванный Combat откатывается к Preparation перед Start Wave, а повторный Continue не начисляет награды повторно. MainMenu предоставляет явные New Game/Continue; Start Wave блокируется при failed save. New Game reset сохраняет recovery copy, а повреждённые или исчерпанные next IDs обрабатываются через backup fallback либо rejection без mutation. Локальные gates: static 38/38, EditMode 261/261, PlayMode 12/12, 0 failed/inconclusive/skipped; визуальный сценарий 1/1 и три кадра 1600×900 с Console 0 errors находятся в `Docs/review/P1.5b/`. Physical iPhone force quit/relaunch, built-player touch, safe area, Simulator, signing и Unity CI остаются NOT VERIFIED / BLOCKED.

## Phase 2 — Elemental vertical slice (3–4 недели)

**P2.1:** all 4 basic archetypes and status pipeline. **P2.2:** 2 hybrid towers + reactions Steam and Storm. **P2.3:** choose/unlock elements after defined waves. **P2.4:** basic ability and boss. **P2.5:** readable touch HUD, explanations and onboarding. **Deliverable:** 1 visually coherent map, 8 waves, one boss, 10 external tests. **Gate G2:** revise design if reactions aren't fun/understandable.

**P2.1a status:** подготовлены спецификация FLAME/TIDE/GALE/STONE, детерминированный status/tick/checkpoint contract, REG-BATTLE-090…127 и план PR P2.1b–P2.1e в `Docs/P2.1A_ELEMENTAL_TOWERS.md` и `Docs/P2.1A_IMPLEMENTATION_PLAN.md`. Все числа обозначены как гипотезы для плейтестов; реализация, reactions, hybrids и element unlocks в этот документационный scope не входят.

**P2.1b–d status:** definitions/schema 2, active status runtime и каталог/UI находятся в `main`; база P2.1e — merge PR #16 (`6b26a87`, 2026-11-15). Реальные Play Mode кадры каталога, боя, Upgrade/Sell/Continue и ограничения сохранены в [P2.1d QA](review/P2.1d/qa.log).

**P2.1 status: DONE после merge P2.1e.** [PR #17](https://github.com/AlexeyKravtsov95/Veilward/pull/17) merged в `main` 2026-11-15, merge commit `5e8f541`. Последовательность P2.1a–e завершена: definitions/schema 2, четыре базовых статуса, каталог/UI и интеграционная проверка. REG-BATTLE-125…127 проверяют saved EightWave, экономику и файловый Continue/Combat rollback. Естественный результат фиксированной стратегии: Defeat на волне 8, tick 3997, HP 0, Gold 112, Kills 46, 8 DoT kills; [balance review](review/P2.1e/balance-review.md), [replay JSON](review/P2.1e/replay-summary.json). Зафиксированные локальные gates P2.1e: static 38/38, EditMode 317/317, PlayMode 15/15, 0 failed/inconclusive/skipped; `git diff --check` PASS. Это завершение технического scope P2.1. **G2 и готовность баланса остаются открытыми:** внешние плейтесты, physical iPhone/touch/safe area/performance и утверждение баланса ещё не выполнены. Реакции/гибриды/unlocks в P2.1 не входят; прежние формулировки «ожидает merge» в отчёте P2.1e относятся к моменту его подготовки.

**P2.2 status: технический scope DONE после review и merge P2.2f.** [PR #23](https://github.com/AlexeyKravtsov95/Veilward/pull/23) merged, merge commit `a506bed`. Definitions, resolver Steam/Storm, production гибриды/schema 2, graybox presentation и детерминированные replay/rollback/impact measurement завершены. Все шесть типов доступны с Preparation по утверждённому временному P-05 до P2.3. [Impact review](review/P2.2f/impact-review.md) не является утверждением баланса. **G2, external playtests, физический iPhone/performance QA, balance approval и TestFlight остаются открытыми.**

**P2.3 status: технический scope DONE.** [PR #32](https://github.com/AlexeyKravtsov95/Veilward/pull/32) merged в `main`, merge SHA `8128010051c2b048b32b0a48df5b862bb2d5a7da`. P2.3a/b/c/d/e/e.1: Domain requirements, native FLAME/GALE и unlock3/6, schema3/legacy routing, UI, natural Victory8 обоих стартов и late file/menu/Combat7. [Acceptance/evidence](review/P2.3e.1/acceptance-matrix.md), [независимое review PASS](review/P2.3e.1/review.md). P2.3e Defeat5 остаётся историческим контролем; его прежние BLOCKED/ожидание merge не являются текущим статусом P2.3. Device/G2, баланс, ART approval и TestFlight отдельно открыты.

**P2.4a status: SPECIFIED, документационный PR #35.** [Способность/босс, API/state/save/input contract и D-01…D-07](P2.4A_ABILITY_BOSS.md), [план #36–40 и REG190…217](P2.4A_IMPLEMENTATION_PLAN.md). Числа предлагаются владельцу; runtime/configs/scenes/art не изменены. Новые REG только SPECIFIED; фактические gates и review — [evidence](review/P2.4a/validation.md). Ability/boss ещё не реализованы.

**ART.1 status: технический прототип влит PR #24 (`e33142a`); направление НЕ утверждено владельцем.** Отдельная `ArtReference` использует сохранённую игровую камеру/масштаб, оригинальные Blender sources → FBX, фрагмент парящего святилища, FLAME «Фонарь углей», Shade и event-driven FLAME stroke. [Спецификация](ART1_VISUAL_PROTOTYPE.md), [материалы просмотра и ограничения](review/ART.1/README.md), [asset manifest](review/ART.1/asset-manifest.md). Проверки Editor и source round trip перечислены в evidence; это не device/performance PASS. Массовое производство и художественная приёмка ожидают решения владельца и проверки на физическом iPhone.

**ART.1.1 status: технический PR #25 влит; художественное утверждение владельца остаётся открытым.** Объём/характер острова, уменьшенные свесы FLAME и контраст нижнего плаща Shade при прежних gameplay coordinates, камере и масштабе. [Спецификация и регрессии](ART1_1_VISUAL_REFINEMENT.md), [before/after, бой и проверки](review/ART.1.1/README.md). Static 38/38, EditMode 547/547, PlayMode 30/30; round trip 8/8 и отрицательный exporter control PASS. [Независимое техническое review](review/ART.1.1/technical-review.md): без открытых блокирующих замечаний. История ART.1 сохранена. Финальное утверждение стиля и device readability остаются открытыми до просмотра владельцем и физического iPhone; массовое производство, self-merge и release не выполняются.

**P2.3e.1 — проверка стратегий:** расширенный ограниченный поиск нашёл natural Victory8 для FLAME и GALE, в отдельных coverage scripts оба Steam/Storm pair+intrinsic с положительным HP loss. [Scripts, бюджет, отсечения и evidence](review/P2.3e.1/validation.md). **VERIFIED** late file/menu matrix: pending/confirmed6, failed-save/retry, Combat7 после kill+positive proc; static38/38, EditMode761/761, PlayMode45/45, Visual2/2, 28 реальных кадров и Console0 unexpected errors; исторические P2.3e Defeat5 остаются контролем. Технический P2.3 DONE после merge #32; device/G2, баланс, ART approval и TestFlight отдельно.

### Последовательность до первой TestFlight

**Технические P2.2/P2.3 DONE → P2.4 способность/босс → оформление первого среза → P2.5 обучение → G2/device QA → M0.** ART direction/device проверка эталона — отдельный обязательный gate перед массовым производством. Полный индекс релизов/зависимостей — [issue #33](https://github.com/AlexeyKravtsov95/Veilward/issues/33); сроки не назначены.

| Этап | Результат и условие перехода | Статус |
|---|---|---|
| P2.2f | Детерминированные матчи/rollback и измерения, независимое review/merge | DONE: PR #23 / a506bed |
| Эталон арта | Фрагмент карты, одна башня, один враг и эффект в едином направлении; Blender `.blend` → FBX → Unity по [ART_PIPELINE](ART_PIPELINE.md) | ART.1 merged PR #24; ART.1.1 технически merged #25; утверждение владельца и iPhone check открыты |
| P2.3 | Настоящее открытие стихий/требования гибридов в Domain и UI | P2.3b/c merged #27/#28; P2.3d merged #30. P2.3e historical Defeat5 сохранён; P2.3e.1: оба старта natural Victory8, оба Steam/Storm pair+intrinsic positive, after6/file/Combat7/menu/visual PASS; [новое evidence](review/P2.3e.1/validation.md). Технический scope DONE после merge #32 / 8128010; G2/device отдельно |
| P2.4 | Базовая способность и босс, проверяемая интеграция восьми волн | #35–39 merged; #40 PR70 revision3 — winning integration, Review до merge |
| Оформление первого среза | Одна оформленная карта, все шесть башен, враги/босс и согласованные UI/VFX/звук | Не выполнено |
| P2.5 | Обучение, объяснения, внешние плейтесты и согласование баланса; G2 остаётся gate | Не выполнен |
| Device QA | Физический iPhone: touch/safe area, background/force quit/Continue, allocations/frame time/memory/thermal | Не выполнен |
| Первая TestFlight | Одна оформленная карта, шесть башен, восемь волн, босс, обучение и согласованные UI/VFX/звук | Не выполнена; отдельное approval |

Технический P2.2 завершён; ART.1 проверяет художественную гипотезу, не закрывая G2 и баланс. Массовое производство начинается только после утверждения эталона владельцем и проверки его в Unity **и на физическом iPhone**. Происхождение/лицензии, source, `.meta`, budgets и import checks — по ART_PIPELINE. ART.1 не добавляет механики или оформление остальных юнитов.

**Обязательное условие владельца для первой TestFlight — готовый арт первого среза.** Graybox с зелёными тестами этого условия не выполняет. Первая TestFlight — ограниченный вертикальный срез, а **полный релиз остаётся отдельной целью**: десять башен, три карты, пятнадцать волн и остальной release scope GDD/Phase 3–5. Ни первая TestFlight, ни полный релиз не отмечены выполненными.

Будущие крупные multi-island карты с мостами/камерой/отдельным балансом, выбор и последовательное открытие миссий, рекорды/звёзды, финальные миссии с боссами и отдельный campaign progress записаны в [BACKLOG](BACKLOG.md). Открытие секторов внутри забега — самостоятельная исследовательская идея. В ART.1.1 эти механики не реализуются; первая TestFlight сохраняет одну законченную миссию с готовым артом.

## Phase 3 — Expand to release content (4–6 недель)

**P3.1:** remaining four hybrid towers, tests, VFX/audio. **P3.2:** 3 unique maps, enemy groups, boss phases. **P3.3:** 15-wave balance, Normal/Hard. **P3.4:** campaigns/results/stars, cosmetics/unlocks. **P3.5:** tutorial polish, status glossary, animation feedback, accessibility. **Deliverable:** content complete build.

## Phase 4 — Platform quality (2–4 недели)

**P4.1:** iPhone/iPad landscape layout + safe areas. **P4.2:** asset budgets, IL2CPP/Metal, profiled stress test. **P4.3:** save migrations, interrupted session, airplane mode. **P4.4:** localization, sound, user settings. **P4.5:** App Store artwork/privacy/terms and IAP product + Restore if paid unlock is selected. **Deliverable:** platform quality для release scope; первая TestFlight вертикального среза имеет отдельную последовательность выше.

## Phase 5 — External beta & App Store (2–3 недели)

**P5.1:** TestFlight + structured feedback (confusion points, loss reasons, device stats). **P5.2:** prioritized bug fixes and balance adjustments. **P5.3:** final smoke on devices, crash-free run, Store metadata, screenshots. **P5.4:** release decision. **Deliverable:** submit-ready build.

## First PR sequence (small, reviewable)

1. `P0.1 project bootstrap` — Unity version/URP/landscape/meta/gitignore/readme; no gameplay.
2. `P0.2 domain skeleton` — testable battle model, config IDs, first pure-C# EditMode tests.
3. `P1.1 enemy wave loop` — spawn/path/leak, deterministic test.
4. `P1.2 tower placement and attack` — one dummy tower, cost/refund/targets.
5. `P1.3 mobile battle UI` — touch placement and HUD, device screenshots.

For each PR: scope, docs updates, test commands+results, on-device evidence if UI/performance changes, known limitations. GPT-6 reviews code architecture, Unity serialization, economy invariants, basic UX, performance regressions and remaining risks before merge.

## Non-negotiable stop rules

- Do not start building 10 towers if a 4-tower demo is not fun.
- Do not purchase expensive art before fixed camera/layout and visual direction are tested on iPhone.
- Do not launch multiplayer/backend before first single-player release is validated.
- Do not mass-produce 3D assets with an agent if their copyright/licensing status is unclear.
- If performance is unstable, fix performance before adding a flood of particles.

## KPI / evaluation (not launch promises)

Playtest comprehension: >=70% discover or execute first reaction following the tutorial; session objective 12–18 min; 3+ viable strategies per map; no reproducible blockers; no rewards duplicated on resume; good frame pacing on baseline iPhone. Store business metrics can only be estimated after testing positioning and discovery; do not invent expected revenue.


**Исторический P2.3e:** A/B Defeat5/tick2246 и ранние ограничения сохранены в [исходном evidence](review/P2.3e/validation.md). Последующий P2.3e.1 закрыл late acceptance без gameplay/balance/config изменений; после review и merge #32 технический P2.3 DONE. Исходные отчёты не переписаны. Device/G2, физический iPhone, баланс, ART approval и TestFlight этим не закрыты.

**Релизные границы по #33:** M0 — одна finished mission/map, шесть башен, восемь волн, одна способность, один босс, tutorial, готовые UI/VFX/audio, human G2/баланс и реальные iPhone QA/profiling; отдельное approval распространения, graybox TestFlight не выпускается. M1 — стабилизация закрытой беты (#57). Полный1.0 —10 башен/3 карты/15 волн/Normal-Hard/кампания/звёзды и отдельный progress save (#58–63); post1.0 EXP — исследование (#64). Эти задачи не расширяют #35 или M0.


**P2.4b/#36: Review, не merged.** Pure Domain «Печати Разрыва» и REG190–197 реализованы после merge #65 от свежего main; production ability-disabled, enabled только internal synthetic fixture. Сохранения/schema4/UI/boss/wave8 — следующие #37–40. D-01…D-07 приняты владельцем как исходные правила, не final balance/G2/device/ART approval. [Фактические gates и независимое review](review/P2.4b/validation.md).

**P2.4c/#37:** schema4, immutable ability checkpoint, старые content IDs/миграции, независимая проверка slots и полный Combat rollback реализованы, ожидают review/merge. Production ability-disabled; enabled persistence только internal synthetic fixture. [Evidence](review/P2.4c/validation.md). UI/final mission/boss остаются #38–40; physical device/G2/ART/release не подтверждаются.

**P2.4d/#38:** UI/preview/Confirm/Cancel/cooldown, input lease/guards и event/VFX consumption реализованы и переданы на Review [PR #68](https://github.com/AlexeyKravtsov95/Veilward/pull/68), в отдельной ветке от merged #67 / `5af2121`. Production ability-disabled; enabled только internal synthetic fixture. Boss/final production activation #39, natural replay #40. [Scope/REG204–208](P2.4D_ABILITY_UI.md), [фактические gates/evidence/review](review/P2.4d/validation.md); статус готовности определяется evidence и owner merge, не этим описанием. Device/G2/ART/release отдельно.

**P2.4e/#39 — In progress / acceptance BLOCKED:** новая versioned ability+boss mission реализована в отдельной ветке, старые factories сохранены. Natural Victory FLAME/GALE не достигнута без изменения принятых чисел; draft Refs-only, без Closes/Done. [Scope](P2.4E_RIFT_WARDEN.md), [evidence](review/P2.4e/validation.md). #40/device/G2/ART/release отдельно.

**P2.4e / #39 — Review (draft), BLOCKED:** [PR #69](https://github.com/AlexeyKravtsov95/Veilward/pull/69), source b970003. Natural Victory FLAME/GALE не достигнута; полные Unity gates FAIL только на этих assertions. 26 Play Mode кадров и независимый source/evidence audit приложены; Refs#39/Refs#40, без закрытия #39, merge/release/TestFlight. [Evidence](review/P2.4e/validation.md).

Доработка PR #69: расширены все ordered choices и законные стратегии, лучшие попытки FLAME/GALE оставляют boss154/68 HP. **Draft / BLOCKED**, Victory assertions не ослаблены; EditMode1016/1018, PlayMode56/58, graphical1/3. Новые26 Play Mode кадров и точные лимиты поиска — [R2 evidence](review/P2.4e/revision-2/validation.md). Старый FAIL evidence сохранён; Refs #39 / Refs #40, без merge/release/TestFlight.

**Актуальный R3 / #39 — Review:** выбран1000HP/armor5 из разрешённой owner matrix, оба natural starts Victory8 и положительная ability по boss, четыре F/T/G coverage counters, natural Victory checkpoint/IO/Retry и terminal Continueoff проверены. Static38/38, Edit1048/1048, Play58/58, graphical3/3 PASS,34кадра; [R3 evidence](review/P2.4e/revision-3/validation.md). R1/R2 BLOCKED выше — исторические итоги. Done только после merge; G2/device/ART/#40 отдельно.


**P2.4f / #40 — revision3, Review до merge:** делегированный HP-проход выбрал600/5 в новом content v2; v1/1000/5 и все прежние evidence bytes сохранены. REG214 обоих стартов и полная winning trace/file/menu/Retry/Combat7–8 matrix зелёные. [Результаты, gates, timing-ограничения и независимое review](review/P2.4f/revision-3/validation.md). #40 остаётся open до фактического merge; human G2/device/ART/#52/#56/release отдельно. Без self-merge/release/TestFlight.
