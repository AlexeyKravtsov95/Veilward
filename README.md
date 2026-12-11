# VEILWARD: Spirit Defense

ART.REWORK.2b (Review до приёмки поля и physical check на TECNO Spark 40) реализует в `Battle.unity` и `BattleSceneBuilder` утверждённый гибрид A + спокойный фон B из PR #130: широкая рисованная 2.5D-диорама с маршрутом слева направо, камера концепта A (`orthoSize = 5.45`, адаптивная `BattleCameraFraming` при `aspect < 1.65`), мягкий низкоконтрастный 3-слойный фон B и компактное Сердце Печати на `(5,2)` (`SealHeartView` с idle-свечением и импульсом при потере `BaseHealth`, паузой и сбросом на `Continue`/`New Game`). Сетка 12×8 (81 строительная / 15 заблокированных клеток), баланс, schema 4, Mobile URP и все 6 принятых Ink-семейств сохранены. Зазор `Start Wave ↔ Сердце` по всем 10 профилям `≥ +38.3 px` в idle и `≥ +38.8 px` в leak (`+58…+61 px` напрямую по нативному PNG `1600×720`; `+87.3/+88.3 px` bbox / `+132 px` PNG на `2560×1600` с `48 px` top bar). Gates: Static 38/38 + project checks, EditMode 1390/1390, PlayMode 137/137, `git diff --check` PASS, Android APK `0.1.0` (`versionCode 3`) готова для TECNO Spark 40 (физический прогон `NOT VERIFIED`). [Спецификация](Docs/ART_REWORK_2B_BATTLEFIELD.md) · [Evidence, кадры и замеры](Docs/review/ART.REWORK.2b/validation.md).

ANDROID.2 / #127 (PR #128, review до physical smoke `AND1-08`) устраняет подтверждённые дефекты совместимости Android на текущей production-сборке (`eight-wave-ability-boss-v2`, `targetSdk 36`, `OpenGLES3`, iOS без изменений): обе landscape-ориентации (`userLandscape=11` + runtime Android `AutoRotation` в `BootstrapLoader`), сброс залипших `_heldPointers` при `OnApplicationPause`/`OnApplicationFocus`, явная политика системного Back в `MainMenu`/`Battle` (включая `ElementChoice → Pause`), clamping `BattleHudSafeArea` и адаптивный fit-scale `Placement Panel` на узких экранах с cutout + 3-button nav, восстановление `VeilwardMusicPlayer` при `OnAudioConfigurationChanged` (в т.ч. `Pause → Resume`). Собрана локальная APK `0.1.0` (`versionCode 2`, `Builds/Android/0.1.0-2/veilward-0.1.0-vc2.apk`, `sourceSHA 317e0080`, ignored), проверена на Android 15 `Pixel_9a` и `Pixel_Tablet` emulators; на `50c2fe1a` зелёные все suites (`EditMode 1371/1371`, полный графический `PlayMode 134/134`, static `38/38`, exporter `12/12` + `22/22`); physical TECNO Spark 40 smoke (`AND1-08`) остаётся `NOT VERIFIED / BLOCKED` до ручного прогона владельцем. [Спецификация](Docs/ANDROID2_DEVICE_COMPATIBILITY.md) · [Evidence и adb-инструкция](Docs/review/ANDROID.2/validation.md).

ANDROID.1 / #123 добавляет воспроизводимую локальную сборку Android APK (`com.veilward.spiritdefense`, `IL2CPP/ARM64`, `minSdk 29`, `targetSdk 36`, `OpenGLES3`, landscape, `Game`, локальная debug-подпись без release keystore) через `Assets/_Game/Scripts/Editor/AndroidBuild.cs` и `Scripts/export-android.py` в существующем checkout без новых worktree, при полном сохранении iOS-поддержки и `Scripts/export-ios.py`. Первая локальная APK `0.1.0` (`versionCode 1`) собрана и прошла `aapt2`/`apksigner`/ZIP-аудит (`Builds/Android/0.1.0-1/veilward-0.1.0-vc1.apk`, ignored); физический Android smoke (`AND1-08`) ожидает ручной проверки владельцем. [Спецификация и adb-инструкция](Docs/ANDROID1_BUILD_FOUNDATION.md) · [Evidence и аудит](Docs/review/ANDROID.1/validation.md). ANDROID.2 (Device Compatibility), ANDROID.3 (Performance & Graphics), ANDROID.4 (signed AAB / Play), SFX (`#49`), `#50`/`#51`/`#100`, QA `#53/#54/#55` и M0/G2 остаются отдельными этапами.

AUDIO.REWORK.1b / #121 развивает принятые демо `#119` в полные бесшовные музыкальные циклы меню (77.84 с) и боя (80.00 с) и интегрирует музыку в `MainMenu` и `Battle`: единый `VeilwardMusicPlayer` (≤2 `AudioSource`, crossfade, `Veilward.mixer` `Master/Music`), `Pause`/background/`2x`/`Victory`/`Defeat` политики и сохраняемые настройки Music/Mute в стиле B (вне `WaveCheckpointEnvelope`). [Спецификация](Docs/AUDIO_REWORK_1B_MUSIC_LOOPS.md) · [Реальное Editor-видео, Vorbis-стыки, PNG и проверки](Docs/review/AUDIO.REWORK.1b/README.md). SFX/общий микс (`#49`), `#100` и физический iPhone (`#53/#54/#55`) остаются отдельными этапами.

ART.REWORK.1e / #117 переводит STORM («Грозовой карп») L1–L3 в стиль «Чернила и фонари», завершая рисованный набор всех 6 семейств: выразительный небесный карп над водно-каменным водоворотом, 9 слоистых RGBA-спрайтов (`Base`/`Crest`/`Carp`), независимый idle и реакция только на собственный выстрел (`InkStormView`), общее основание и `Muzzle` для прежнего грозового заряда `HybridProjectilePool`, цепной `Intrinsic`/`StatusPair` атрибуции и всех 5 принятых семейств. [Спецификация](Docs/ART_REWORK_1E_STORM.md) · [GameView PNG (Mobile URP), видео и проверки](Docs/review/ART.REWORK.1e/README.md). Device Deferred QA #53/#54/#55; родители #44/#100, враги #46 и музыка #49 отдельно.

ART.REWORK.1d / #115 переводит STEAM («Туманная лисица») L1–L3 в стиль «Чернила и фонари»: выразительная стоящая Туманная лисица у открытой ритуальной чаши пара, 9 слоистых RGBA-спрайтов (`Shrine`/`Plume`/`Spirit`), независимый idle и реакция на собственный выстрел (`InkSteamView`), общее основание и `Muzzle` для прежнего парового импульса `HybridProjectilePool` и раздельной атрибуции Steam `Intrinsic`/`StatusPair`. [Спецификация](Docs/ART_REWORK_1D_STEAM.md) · [GameView PNG (Mobile URP), видео и проверки](Docs/review/ART.REWORK.1d/README.md). Device Deferred QA #53/#54/#55; STORM и музыка отдельно.

ART.REWORK.1c / #113 переводит STONE («Осколочная печать») L1–L3 в стиль «Чернила и фонари»: тяжёлый дух-хранитель расколотой каменной печати с резной полумаской/венцом и молотом у низкого монолитного святилища, 9 слоистых RGBA-спрайтов (`Shrine`/`Seal`/`Spirit`), независимый idle и тяжёлый shot response (`InkStoneView`), общее основание и `Muzzle` для прежнего снаряда STONE, `Crack` и реакций. [Спецификация](Docs/ART_REWORK_1C_STONE.md) · [GameView PNG, видео и проверки](Docs/review/ART.REWORK.1c/README.md). Device Deferred QA #53/#54/#55; STEAM/STORM и музыка отдельно.

ART.REWORK.1b / #111 переводит GALE («Ветряной талисман») L1–L3 в стиль «Чернила и фонари»: выразительный дух-хранитель ветра с веером у святилища бумажных печатей, 9 слоистых RGBA-спрайтов (`Shrine`/`Talisman`/`Spirit`), независимый idle и реакция на выстрел (`InkGaleView`), общее основание и `Muzzle` для прежнего снаряда GALE, `Gust` и реакций. [Спецификация](Docs/ART_REWORK_1B_GALE.md) · [GameView PNG, видео и проверки](Docs/review/ART.REWORK.1b/README.md). Device Deferred QA #53/#54/#55; STONE/STEAM/STORM и музыка отдельно.

ART.REWORK.1a / #109 переводит TIDE («Колокол прилива») L1–L3 в стиль «Чернила и фонари»: выразительный водяной дух-хранитель у звонницы, 9 слоистых RGBA-спрайтов (`Shrine`/`Bell`/`Spirit`), независимый idle и реакция на выстрел (`InkTideView`), общее основание и `Muzzle` для прежнего снаряда TIDE и Wet. [Спецификация](Docs/ART_REWORK_1A_TIDE.md) · [GameView PNG, видео и проверки](Docs/review/ART.REWORK.1a/README.md). Device Deferred QA #53/#54/#55; остальные 4 семейства и музыка отдельно.

UI.REWORK.1 / #103 переносит «Чернила и фонари» в MainMenu, Battle HUD и карточки uGUI. [Контракт](Docs/UI_REWORK_1_DESIGN.md) · [Кадры GameView, видео и проверки](Docs/review/UI.REWORK.1/README.md).

VFX.1d / #93 оформляет Печать Разрыва и четыре сигнала Стража. Применение и попадания используют события симуляции. [Спецификация и регрессии](Docs/VFX1D_RIFT_SEAL_BOSS.md) · [Приёмка VFX.1](Docs/review/VFX.1d/README.md). Проверка на iPhone отложена до QA #53/#54/#55.

VFX.1c / #92 добавляет короткий паровой импульс STEAM и сегментированный разряд STORM. Паровая реакция и штормовые дуги отражают фактические попадания, включая captured цели после удаления. [Контракт и регрессии](Docs/VFX1C_HYBRID_REACTIONS.md) · [Editor evidence](Docs/review/VFX.1c/README.md). Физический iPhone отложен до QA #53/#54/#55.

24.11.2026 — VFX.1b/#91: TIDE/GALE/STONE получают отдельные moving shapes в bounded pool12/48renderers; Burn/Wet/Gust/Crack — два prebuilt slot graphics по live snapshots. FLAME/двеslots/inspector/gameplay прежние. [Спецификация и regression plan](Docs/VFX1B_BASIC_SHOTS_STATUS.md); Editor evidence/review — в Docs/review/VFX.1b. Device Deferred QA53/54/55, self-merge/release не выполняются.

VFX.1a / #90: production FLAME переходит на движущийся огненный снаряд с ограниченным pool; Domain damage/timing остаются прежними. [Спецификация и regression scenarios](Docs/VFX1A_FLAME_PROJECTILE.md). Editor scope VERIFIED: Static38/Edit1252/Play96, [production Update видео и evidence](Docs/review/VFX.1a/README.md); [независимое review](Docs/review/VFX.1a/review.md) без блокирующих замечаний; Device Deferred QA53/54/55, без self-merge.


ART.5 / #46 в работе: original Shade и Страж Разрыва, пять animation clips каждого, production ID binding и bounded visual lifetime. [Контракт](Docs/ART5_ENEMIES.md), [новые evidence](Docs/review/ART.5/README.md). Gameplay600/5/content/save прежние; Device Deferred53/54/55, review/owner merge отдельно.


**ART.4 / #45 — production окружение первой Battle-карты, Review до owner merge.** Объёмный парящий остров, путь/build sockets, вход/Сердце и периферийный сад работают в MainMenu→NewGame/Continue при прежних gameplay coordinates/camera/save contracts. [Спецификация](Docs/ART4_PRODUCTION_MAP.md), [actual Editor PNG/непрерывное видео и проверки](Docs/review/ART.4/README.md). Parent ART3/#44 принят после merge87:6семейств/18моделей. Device Deferred to prerelease QA #53/#54/#55; враги46/VFX47/UI48/G2/release отдельно. Нижние записи прежних пакетов сохраняют исторические статусы.

ART.3f/#86: STORM «Грозовой карп» L1–L3 и шесть семейств в прежнем FlameModelBinding. [Спецификация/regressions](Docs/ART3F_STORM_LEVELS.md), [новые Editor/source/Battle evidence](Docs/review/ART.3f/validation.md). Добавлено optional stormLevels; GUID/legacy fields/fallback и gameplay/config/schema4 сохранены. Device Deferred to prerelease QA #53/#54/#55; parent44 остаётся5/6 до приёмки/merge, finalVFX/G2/release отдельно.


ART.3d/#82: STONE «Осколочная печать» L1–L3 и единый FLAME/TIDE/GALE/STONE binding. [Спецификация/regressions](Docs/ART3D_STONE_LEVELS.md), [актуальный Editor/source proof и read-only verifier](Docs/review/ART.3d/README.md). Добавляется optional stoneLevels, прежние serialized fields/GUID и один fallback owner сохраняются. Domain/configs/schema4 неизменны. Device Deferred to prerelease QA #53/#54/#55; Parent44 и STEAM/STORM отдельно.

ART.3c/#80: GALE «Ветряной талисман» L1–L3 и единый FLAME/TIDE/GALE binding. [Спецификация/regressions](Docs/ART3C_GALE_LEVELS.md), [текущий Editor/source proof и read-only verifier](Docs/review/ART.3c/README.md). Device Deferred to prerelease QA #53/#54/#55; родитель #44 и остальные три семейства отдельно.

ART.3b/#78 выполняется от принятой FLAME линейки PR77: TIDE «Колокол прилива» L1–L3 и общий production FLAME/TIDE model binding. [Спецификация/regressions](Docs/ART3B_TIDE_LEVELS.md), [Editor кадры/видео и проверки](Docs/review/ART.3b/README.md). Device Deferred to prerelease QA #53/#54/#55 по решению владельца20.11.2026; текущая приёмка — source/import и реальные Unity Editor/Play Mode проверки. Исторические device evidence прежних пакетов сохраняются; итоговый iPhone performance/readability PASS этим не заявляется.

Unity-проект мобильной tower defense игры для iOS. **Технический P2.3 DONE** после merged [PR #32](https://github.com/AlexeyKravtsov95/Veilward/pull/32), `8128010`: native FLAME/GALE, unlock3/6, schema3/legacy Continue, natural Victory8 обоих стартов и late file/menu/Combat7. [Evidence P2.3e.1](Docs/review/P2.3e.1/validation.md) дополняет сохранённый исторический P2.3e Defeat5. Баланс/G2, device QA и ART approval отдельно открыты.

P2.4a–d merged в PR #65–68; D-01…D-07 приняты владельцем. **P2.4e/#39 — R3 Review:** по разрешённому balance pass выбран boss1000HP/armor5; оба natural starts Victory8, прежние saves/rules сохранены. Editor acceptance и полные suites зелёные; merge/release не выполнялись. [Evidence P2.4e](Docs/review/P2.4e/validation.md), [план #36–40](Docs/P2.4A_IMPLEMENTATION_PLAN.md). M0/device/G2/ART и полная #40 integration matrix — отдельные gates.

## Рабочий checkout

По решению владельца #84 от 22.11.2026 задачи/review/проверки используют отдельную Git-ветку в текущем существующем checkout и его Library. Новые worktree/клоны/полные копии проекта не создаются; чужие изменения и исторические evidence сохраняются без reset/clean/автоматического stash. Unity runs и изменения последовательны, одним владельцем. Актуальный контракт STEAM — [ART3E](Docs/ART3E_STEAM_LEVELS.md); source/evidence gates и малые negative controls — по [ART_PIPELINE](Docs/ART_PIPELINE.md).

## UI.1 — интерфейс миссии (#48)

Main Menu и Battle используют игровые карточки uGUI, компактный HUD и общую safe area. В Main Menu доступны «Продолжить», одноэкранная карта кампании с десятью миссиями и отдельные настройки. `F3` в Editor и Development Build открывает диагностику боя. [Критерии карты кампании](Docs/CAMP_MENU_MAP.md) · [Приёмка одноэкранной карты](Docs/review/CAMP-MAP-SINGLE-SCREEN/README.md) · [Грозовой перевал](Docs/STORM_PASS.md) · [Затопленный архив](Docs/SUNKEN_ARCHIVE.md) · [Алые врата](Docs/CRIMSON_GATE.md) · [Последняя печать](Docs/THE_LAST_SEAL.md) · [Спецификация, touch targets и регрессии](Docs/UI1_PRODUCTION_UI.md)

## Окружение

- Unity: **6000.3.28f1 (8f082d2fe476)** — Unity 6.3 LTS.
- Render pipeline: **URP 17.3.0**.
- Unity CLI: **1.0.0-beta.17**.
- Python 3 для проверки JSON-результата при запуске тестов в открытом Editor.
- Для iOS-сборки необходимы установленный модуль **iOS Build Support** и активная Unity license.
- Активная платформа: **iOS**; IL2CPP, ARM64, минимальная iOS **17.0**.
- Ориентация: только **Landscape Left / Landscape Right**.

Не изменяйте patch-версию Unity и версии пакетов без отдельного согласования.

## Структура проекта

```text
Assets/_Game/
├── Art/
├── Audio/
├── Configs/
├── Prefabs/
├── Scenes/
├── Scripts/
│   ├── Application/
│   ├── Domain/
│   ├── Editor/
│   ├── Infrastructure/
│   └── Presentation/
└── Tests/
    ├── EditMode/
    └── PlayMode/
```

Runtime-сборка: `Veilward.asmdef`. Editor-only код вынесен в `Veilward.Editor.asmdef` с `includePlatforms: ["Editor"]`, поэтому `BattleSceneBuilder` не входит в player-сборки. `BootstrapLoader` загружает `MainMenu`; при прямом запуске Battle `BattleSceneController` управляет тестовой симуляцией и её отображением.

## P1.2 Grid & Tower Placement

Чистая C#-сборка `Veilward.Domain.asmdef` имеет `noEngineReferences: true` и не зависит от `UnityEngine`, Scene или `MonoBehaviour`. `BattleSimulation` владеет картой, золотом, занятостью клеток, башнями, spawn, движением, leaks и фазами. Presentation обрабатывает ввод и отражает состояние, но не изменяет золото или занятость напрямую.

`Assets/_Game/Configs/TestWave.asset` задаёт сетку **12×8**, origin `(-6,-4)`, cell size 1, стартовые **150 gold** и Test Tower ценой **60 gold**. Маршрут неизменяемый: `(-5,-2) → (0,-2) → (0,2) → (5,2)`. Пять Shade имеют HP 100, speed 1.5, leak damage 1 и spawn на тиках **0/30/60/90/120**. Здоровье базы — 20; Presentation вызывает фиксированные шаги **30 Hz**.

Для проверки откройте `Assets/_Game/Scenes/Battle.unity` напрямую и войдите в Play Mode. Начальная фаза — `Preparation`, врагов нет. Первый tap по свободной клетке открывает каталог без покупки; выбор FLAME/TIDE/GALE/STONE показывает stats и preview. **Confirm** строит выбранный тип за 70/60/80/90 gold соответственно; **Cancel** отменяет выбор. Клетки маршрута, занятые клетки и строительство в `Combat` отклоняются без изменения золота. **Start Wave** запускает волну вручную и идемпотентен. HUD показывает Gold, Towers, tick, фазу, здоровье базы и число активных врагов. После пяти leaks фаза становится `WaveComplete`, а здоровье базы — 15.

Graybox-сцену и assets можно повторно сгенерировать через пункт меню **Veilward → Build P1.3 Battle Scene**. Builder получает карту, маршрут и боевые параметры из `BattleScenarioConfig`, создаёт 96 cells, tower prefab, selection/preview, range preview, health bars, HUD и Input System EventSystem. Повторная генерация не перезаписывает `towerRange`, `towerFireRate` или `towerDamage` существующего `TestWave.asset`; значения по умолчанию назначаются только при создании отсутствующей конфигурации. Обязательные ссылки контроллеров проверяются после сохранения.

## P1.3 Targeting & Combat

Каждый боевой тик выполняет стадии **Advance Tick → Spawn → Movement/Leaks → Tower Attacks → Death/Removal → Defeat/WaveComplete**. Test Tower имеет **Range 3, FireRate 2, Damage 25**: интервал атаки вычисляется как `max(1, round(30 / FireRate))`, то есть 15 тиков. Без цели cooldown не запускается.

Стратегия **First** выбирает живого врага в радиусе с максимальным прогрессом по пути; при равенстве выбирается минимальный Enemy ID. Башни атакуют по Tower ID. HP ограничено нулём, смерть засчитывается один раз, погибшие удаляются после всех атак тика и не наносят leak damage. Атаки публикуют `AttackEvent` с Domain-позицией цели, зафиксированной непосредственно в момент урона. Presentation обрабатывает и очищает список после каждого fixed step, создавая короткий beam по координатам события без обращения к Enemy View или уже удалённой цели. Health bars отражают Domain HP, HUD дополнительно показывает **Kills**, а selection отображает configured range.

Для ручной проверки выберите свободную клетку рядом с началом маршрута, подтвердите постройку и нажмите **Start Wave**. Видимые beams и уменьшение health bars соответствуют атакам; уничтоженные враги исчезают и увеличивают Kills без уменьшения Base Health.

Порядок сцен в Build Settings:

1. `Assets/_Game/Scenes/Bootstrap.unity`
2. `Assets/_Game/Scenes/MainMenu.unity`
3. `Assets/_Game/Scenes/Battle.unity`

`MainMenu` не изменялось; переход из меню в Battle в этом тикете не добавляется.

## P1.4a Multi-Wave Lifecycle & Rewards

`Assets/_Game/Configs/EightWave.asset` задаёт восемь волн с количеством Shade **5, 6, 7, 8, 9, 10, 11, 12** и ссылается на `TestWave.asset` через `sharedScenario`, не дублируя карту, маршрут и боевые параметры. Каждый kill приносит **5 gold**, завершение волны — **20 gold**, включая финальную. Leak не даёт награды; Defeat не даёт wave bonus; начисление Gold насыщается на `int.MaxValue`.

**Start Wave** переводит Preparation в Combat, **Next Wave** доступен только в WaveComplete и переводит к следующей Preparation. Между волнами сохраняются глобальный tick, Enemy/Tower IDs, башни и cooldown, Gold, Base Health и Kills. Последняя волна завершается Victory; повторные и недопустимые команды не меняют состояние. HUD показывает `Wave: current / count`, Phase и terminal Result. Legacy `TestWave.asset` остаётся single-wave с bonus 0 и финальной фазой WaveComplete.

Актуальную graybox-сцену и оба config можно повторно сгенерировать через **VEILWARD → P1.4b Build**. Builder сохраняет существующие настройки волн, наград, боя и уровней башни; validator проверяет EightWave, экономические панели, кнопки и остальные обязательные ссылки.

## P1.4b Tower Economy

Test Tower имеет три serialized уровня с Damage **25/35/50**, Range **3**, FireRate **2** и стоимостью покупки/улучшений **60/50/80 gold**. `InvestedGold` равен **60/110/190**, а refund при продаже округляется вниз до 70%: **42/77/133 gold**. Level 2 и Level 3 хранятся в `towerUpgrades`; прежние serialized поля остаются источником Level 1.

Occupied cell в Preparation открывает Tower Panel с характеристиками, стоимостью следующего Upgrade и текущим refund. **Upgrade** и **Sell** выполняются только через атомарные Domain-команды в Preparation; в Combat характеристики доступны только для чтения. Upgrade сохраняет TowerId, координату и cooldown. Sell требует отдельного подтверждения, привязанного к выбранному TowerId: прямой ConfirmSell без Request или после смены selection отклоняется без изменения Gold/Grid. При открытом диалоге конфликтующие действия и кнопки заблокированы; Cancel восстанавливает их без Domain mutation. Подтверждённая продажа удаляет Tower View, освобождает только принадлежащую башне клетку, начисляет refund один раз и очищает selection/confirmation. Повторная постройка получает новый монотонный TowerId.

Полный контракт находится в `Docs/P1.4B_TOWER_ECONOMY.md`, regression scenarios — `REG-BATTLE-025…050` в `Docs/REGRESSION.md`.

## P1.4c Gameplay Validation & Balance Baseline

PR #10 (`dc17cca`) merged в `main` 2026-11-10. Добавлены deterministic replay трёх стратегий и сохранённого FlexibleEconomy flow, включая Sell/Rebuild с новым TowerId; зафиксированы результаты восьми волн и десять реальных Play Mode кадров 1600×900. Финальные локальные gates: **38/38 static self-tests**, **208/208 EditMode**, **3/3 PlayMode**, 0 failed/inconclusive/skipped и `git diff --check` PASS. Контракт и balance review находятся в `Docs/P1.4C_VALIDATION_SPEC.md` и `Docs/P1.4C_BALANCE_REVIEW.md`.

## P1.5a Pause & Background

`BattlePauseController` хранит latched manual pause, application pause и focus. Background/focus loss ставят игру на паузу, но возврат не снимает её автоматически; Resume доступен только при активном focused application. Во время паузы fixed-step simulation, gameplay commands/buttons и attack beams останавливаются, accumulator очищается, а первый resumed Update не выполняет catch-up. Selection и Sell confirmation отменяются без изменения Gold/Grid. Полноэкранный Pause Overlay блокирует raycasts, а Resume подавляет сквозной world pointer на текущий кадр. `Time.timeScale`, Domain balance и disk persistence не изменяются.

Полный контракт находится в `Docs/P1.5A_PAUSE_BACKGROUND.md`, regression scenarios — `REG-BATTLE-054…066`. Три кадра 1600×900, telemetry Pause/Resume и фактический scenario Console report с 0 errors находятся в `Docs/review/P1.5a/`. Это Editor Play Mode evidence, не physical iOS verification.

## P1.5b Wave Checkpoint & Continue

Версионированный JSON checkpoint содержит только safe-wave состояние Preparation, WaveComplete, Victory или Defeat: phase/wave/tick, HP/Gold/Kills, next IDs и towers с координатами, Level/InvestedGold/NextAttackTick. Enemies, spawn index, RNG, AttackEvents и UI transients не сериализуются. Прерванный Combat восстанавливается в Preparation перед Start Wave; повторный Continue не начисляет награды повторно. `wave-checkpoint-v1.json` записывается через validated temp и атомарную замену с `.bak`; load проверяет primary, затем backup. Failed save блокирует Start Wave, но не откатывает успешную live Build/Upgrade/Sell command. New Game создаёт recovery copy до удаления слотов и восстанавливает primary при failed reset, включая ошибку на BackupPath; повреждённые исчерпанные next IDs вызывают fallback на backup, а безопасное исчерпание счётчиков отклоняет команду без Domain mutation.

MainMenu предоставляет явные **New Game** и **Continue**. Continue доступен только для совместимых Preparation/WaveComplete; terminal checkpoint не перезапускает матч. Прямой запуск Battle без session context использует in-memory store и не читает/пишет реальный `persistentDataPath`. Полный контракт — `Docs/P1.5B_WAVE_CHECKPOINT.md`, regression scenarios — `REG-BATTLE-067…089`. Три реальных Editor Play Mode кадра 1600×900, sanitized `checkpoint-example.json`, telemetry и Console audit с 0 errors находятся в `Docs/review/P1.5b/`.

## P2.1b Elemental Definitions & Checkpoint Schema 2

`TestWave.asset` содержит четыре validated архетипа **flame/tide/gale/stone**, по три уровня с полными параметрами статусов и ArmorPenetration; Shade имеет Armor 0, а legacy `test-tower` сохранён без статуса и скрыт из Build UI. Domain поддерживает строительство по `TowerDefinitionId`, Upgrade следующего уровня того же типа и Sell с refund от фактического InvestedGold. Активные статусы добавлены в P2.1c; актуальный порядок тика и формулы описаны в `Docs/TECH_DESIGN.md`.

Checkpoint schema 2 добавляет обязательный `towerTypeId`. При Continue совместимый schema 1 мигрируется в памяти: каждая старая башня явно становится `test-tower`, остальные поля сохраняются, source JSON не перезаписывается. Следующий Save использует прежние `wave-checkpoint-v1.json`, temp/atomic replace и backup, но записывает schema 2. Missing/empty/unknown type отклоняется, а валидный backup остаётся доступен. Подробности — `Docs/P2.1A_ELEMENTAL_TOWERS.md` и REG-BATTLE-090…099 в `Docs/REGRESSION.md`.

## P2.1c–e: стихийный матч и проверяемые результаты

Burn наносит DoT, Wet замедляет движение, Gust усиливает последующие прямые атаки, Crack уменьшает броню. Каталог показывает четыре типа, уровни/статусы/цену Upgrade и refund Sell; Combat read-only, Pause и подтверждение продажи блокируют действия. Сохраняются типы, уровни, вложения, cooldown и next IDs; прерванный Combat повторяется с сохранённой Preparation без наград попытки.

`BattleElementalReplayTests` воспроизводит saved EightWave через public commands. Зафиксирована стратегия со всеми четырьмя статусами, Upgrade и Sell/Rebuild: **Defeat, волна 8, tick 3997, HP 0, Gold 112, Kills 46, 8 DoT kills**. Победа не является условием теста. Два полных прогона и прохождение с файловым Continue/rollback совпадают. [Balance review](Docs/review/P2.1e/balance-review.md) и [JSON по волнам](Docs/review/P2.1e/replay-summary.json) отделяют измерения от гипотез; P2.1e merged в PR #17.

Сохранено визуальное evidence P2.1d: [каталог](Docs/review/P2.1d/01-catalog.png), [preview](Docs/review/P2.1d/02-preview.png), [статус в бою](Docs/review/P2.1d/03-status-combat.png), [Upgrade](Docs/review/P2.1d/04-upgraded-panel.png), [Sell](Docs/review/P2.1d/05-sell-confirmation.png), [Continue](Docs/review/P2.1d/06-continued-tower.png), [QA log](Docs/review/P2.1d/qa.log). Новые визуальные изменения в P2.1e отсутствуют. Editor tests/screenshots не подтверждают iPhone, реальные touch/safe area/background, производительность или готовность баланса.

## P2.2c: runtime реакций (без production включения)

Pure C# `ReactionResolver` разрешает Steam/Storm после direct damage event и обычного статуса выжившей primary. Он планирует ограниченный набор целей, резервирует общие primary/secondary окна по виду на 60 ticks, затем наносит secondary damage через long floor/saturation и armor/Crack. Смерти и награды остаются в существующем pipeline. `EnemyState.LastSteamTick/LastStormTick` доступны только для чтения.

`BattleSimulation` принимает optional `ReactionCatalog`, сохраняет прежние constructors и предоставляет read-only `ReactionEvents`/`DamageEvents` с явными clear methods. `BattleSceneController` очищает все три потока в `finally` после каждого fixed Step; на этапе P2.2c новая telemetry отбрасывалась без VFX; P2.2e добавил её отображение. Успешный Restore очищает transient state, rejected Restore его сохраняет. До P2.2d public config использовал Empty; internal factory с явным Empty сохраняет historical P2.1e fixture. Saved configs, сцены, UI, schema и баланс не менялись. [Проверки и ограничения](Docs/review/P2.2c/README.md); независимый PR review обязателен до merge.

## P2.3c: schema 3 и совместимость progression

Safe-wave checkpoint теперь пишет schema **3** с deep-copy progression. На этапе P2.3c public New Game оставался all-open; P2.3d ниже включает native. Native contract проверяется через opt-in test factory; `eight-wave-unlocks-v1` принимает родной checkpoint или ровно прежний `eight-wave-v1`, single-wave остаётся отдельным.

Schema 1/2 мигрируются только в памяти: прежние башни v1 → `test-tower`, v2 сохраняет точные типы/уровни/вложения/cooldown/ID/cells, включая Steam/Storm. Legacy получает все четыре стихии без earned/spent/history/pending и backfill. Следующий Save пишет schema 3 с прежним content ID. Decode → normalize → factory → Domain validation выполняются независимо для primary/backup; Load не меняет bytes. Повреждённый primary не вытесняет валидный backup.

Успешный Confirm сохраняется даже без смены фазы. Failed save оставляет live-команду, блокирует Start/Next до успешного Retry Save и допускает полный откат к durable snapshot после выхода. Eligibility проверяется до файловых side effects; Next сохраняет WaveComplete до перехода и Preparation после него. [REG-174…183](Docs/REGRESSION.md), [evidence и ограничения](Docs/review/P2.3c/validation.md). P2.3c не подтверждал production UI; проверки P2.3d приведены ниже, device QA и баланс остаются открыты.

## Настройки репозитория

- Asset Serialization: **Force Text**.
- Version Control: **Visible Meta Files**.
- Unity `.meta` файлы коммитятся вместе с assets.
- `Library`, `Temp`, `Logs`, `UserSettings`, результаты тестов и сборки исключены через `.gitignore`.

## Quality Gates

Обязательные команды:

```bash
./Scripts/run-static-checks.sh
./Scripts/run-edit-mode-tests.sh
./Scripts/run-play-mode-tests.sh
git diff --check
```

Static checks не требуют Unity license: Python stdlib tests проверяют сами validators, CI security contract и fake Unity runner backends, затем Unity version/revision, frozen direct package baseline и lock, paired/orphan `.meta`, GUID и Assembly Definitions. Локальный результат P2.1e: **38/38 static self-tests passed**, project checks PASS.

EditMode suite покрывает Domain, regression contract `REG-BATTLE-001…127`, typed catalog/economy, checkpoint round-trip/migration/validation/storage, MainMenu, сохранённые сцены и воспроизводимость генератора. Локальный результат P2.1e: **317/317 EditMode tests passed**, 0 failed/inconclusive/skipped. PlayMode дополнительно проверяет реальные MainMenu/Battle scene reloads, interrupted Combat → restored Preparation, repeated Continue без duplicate rewards и изоляцию direct Battle: **15/15 PlayMode tests passed**, 0 failed/inconclusive/skipped. `git diff --check`: PASS; `Packages/manifest.json` и `Packages/packages-lock.json` не изменялись.

Runners принимают только полный успех: `Total > 0`, `Passed == Total`, а `Failed`, `Inconclusive` и `Skipped` равны нулю. XML validator независимо проверяет NUnit/JUnit reports. Default `auto` сохраняет локальный Unity CLI path с JSON summary; во время Play Mode domain reload временный `EDITOR_NOT_RUNNING` повторно опрашивается до общего deadline, остальные ошибки завершают run. Self-hosted CI явно вызывает `run-unity-tests.sh <Mode> batch` и получает NUnit XML и log для EditMode/PlayMode. Batch отклоняет resident Editor или live descriptor и не запускает второй Editor. В clean checkout используется `UNITY_EDITOR_PATH` либо стандартный Unity Hub path; batch mode получает `-buildTarget iOS` и сохраняет report/log в ignored `TestResults`. Batch test invocation не передаёт `-quit`, потому что на Unity 6000.3.28f1 это завершало Editor до фактического Test Runner run; report проверяется только после реального завершения tests.

GitHub Actions workflow `Quality Gates` выполняет static checks на PR/push в `main` на `ubuntu-latest`. Отдельный workflow `Unity Personal Tests` запускает EditMode/PlayMode только вручную при `github.ref == refs/heads/main` через `[self-hosted, macOS, veilward-unity-personal]`. Checkout закреплён на `github.sha` и сверяет фактический HEAD с ожидаемым SHA. Unity Personal активируется владельцем через Unity Hub: workflow не использует GameCI, ALF/ULF, Unity account secrets или serial. Сейчас Unity CI **NOT VERIFIED / BLOCKED**, потому что runner не зарегистрирован и полный manual PASS ещё не получен. Автоматический запуск непроверенного PR-кода на self-hosted runner не разрешён. Процедура изоляции и включения описана в `Docs/QUALITY_GATES.md`; регрессионный контракт — в `Docs/REGRESSION.md`.

## iOS build и Play Mode evidence

Unity создаёт Xcode project для iOS. Apple signing, provisioning и установка на устройство выполняются владельцем проекта; приватные credentials в репозиторий не добавляются. Для P1.5b новый iOS export не запускался; предыдущие exports без signing не являются device-проверкой текущего scope.

P1.5b проверен в настоящем Editor Play Mode через реальные `Button.onClick.Invoke` и Presentation placement API: New Game → Build/Upgrade → interrupted Combat с Gold 45/Kills 1 → MainMenu Continue → restored Preparation с Tick 0/Gold 40/Kills 0/Tower Level 2, затем отдельный New Game flow до WaveComplete с Gold 135/Kills 5. Три кадра **1600×900**, точная команда, telemetry и ограничения находятся в `Docs/review/P1.5b/qa.log`. Scenario Console listener записал **0 errors** и 6 Editor rendering warnings; временный QA-код и raw Editor log не входят в изменения.

**Физический iPhone не проверялся.** Force quit/relaunch, built-player touch, signing, safe area, производительность, Simulator и реальные iOS background/focus для P1.5b также не проверялись. Ветка передаётся на независимый review; self-merge не выполняется.


## P2.2d — гибриды и production config

Shared `TestWave.asset` содержит global Steam/Storm (60 ticks) и три уровня `steam`/`storm` по §6 [спецификации](Docs/P2.2A_REACTIONS.md). Каждый гибрид делает обычный direct hit и единственный intrinsic запрос общего resolver, без StatusEffect/ArmorPenetration. `EightWave.asset` хранит ссылку на TestWave без собственных копий tower/reaction catalogs. Invalid/частичные данные отклоняются; builder расширяет только полный прежний набор четырёх типов и сохраняет корректные данные при повторном запуске.

Schema version **2**, content IDs и Store/migration API сохранены: payload определяется типом/уровнем, transient бой не сериализуется. Historical P2.1e replay использует явный internal Empty и прежние expectations/evidence. Новые данные, экономика/отказы, совместимость saves и публичная production factory покрыты REG-BATTLE-146…153. [Evidence, реальные Play Mode кадры и ограничения](Docs/review/P2.2d/README.md). Причинная визуализация проверена в P2.2e; physical device, performance и balance не подтверждены; G2 открыт.

## P2.2e — читаемость реакций и inspector

Graybox Presentation показывает captured Steam ring/impacts и Storm chain, два overhead slots с cause/intrinsic cue, read-only enemy inspector и общий итог фактических hits/AppliedHpLoss. Preview/panel объясняют intrinsic параметры/условия и базовые пары. Pool ограничен, fixed-Step events очищаются в finally, Pause и Restore/Continue/New Game покрыты regressions. Domain/balance/configs/packages не менялись.

Локальные gates: static 38/38, EditMode 520/520, PlayMode 24/24, 0 failed/skipped/inconclusive. [14 реальных Editor Play Mode кадров, Console audit, source SHA и ограничения](Docs/review/P2.2e/README.md). Synthetic fixtures явно обозначены; physical iPhone/performance/баланс/G2 не подтверждены, полный replay/impact проверяется в P2.2f. PR требует независимого review; self-merge/release не выполняются.

## P2.2f — полные replay и файловый rollback

`BattleReactionReplayTests` сравнивает каждый tick/receipt/event полного матча дважды: явный internal `ReactionCatalog.Empty` сохраняет исторический P2.1e JSON; matched использует тот же basic command script с production реакциями; STEAM/STORM имеют отдельные scripts с обычными 150 Gold / 20 HP. HP loss/overkill/lethal сверяются по enemy ID с реальным HP и единственной reward. Suppressions вычисляет test-only observer по snapshots/events, без production log. Synthetic armor fixture сохранён отдельно от saved матчей.

Файловый Store/CheckpointController rollback после настоящего reaction kill возвращает Preparation, HP/Gold/Kills/IDs/cooldown/Grid и очищает enemies/statuses/timestamps/events. Два повторения prefix и последующий полный матч совпадают с control; настоящий MainMenu Continue/Next в PlayMode не повторяет наград. [Результаты, команды, SHA и ограничения](Docs/review/P2.2f/impact-review.md), [проверяемый JSON](Docs/review/P2.2f/replay-summary.json). Runtime/цены/волны не изменены.

[План до первой TestFlight](Docs/ROADMAP.md): после P2.2f — утверждённый на iPhone эталон арта, P2.3, P2.4, оформление среза, P2.5 и device QA. Обязательное условие владельца — готовый арт первого среза: одна оформленная карта, шесть башен, восемь волн, босс, обучение и согласованные UI/VFX/звук. Полный релиз (10 башен/3 карты/15 волн) — отдельная цель. Физические device/performance, external playtests, balance approval и G2 открыты.

Финальные локальные gates P2.2f: **38/38 static**, **529/529 EditMode**, **25/25 PlayMode**, 0 failed/skipped/inconclusive; `git diff --check` PASS. [XML, SHA256 и commit проверенных исходников](Docs/review/P2.2f/gates.json).

## P2.3d: native EightWave и выбор стихий

New Game использует `eight-wave-unlocks-v1`: обязательный FLAME/GALE без preselect, затем только закрытые стихии после волн 3/6. Tap меняет preview, Cancel очищает его, Confirm открывает стихию и сохраняет checkpoint. Межволновой Confirm оставляет WaveComplete: Next и Start требуют отдельных действий. Malformed/missing native settings отклоняются; общие combat data по-прежнему в TestWave.

Все шесть карточек показывают цену, доступность и missing elements; locked description не создаёт world preview и не покупается. Pause/background очищают preview и замораживают симуляцию, Resume не подтверждает выбор. Единый guard защищает UI callbacks и public gameplay API от Pause/чужого modal. При failed save видна ошибка и Retry Save; Retry только сохраняет, Start/Next могут повторить safe save после восстановления storage. Continue восстанавливает pending/confirmed без preview и повторной награды. Старые armies продолжаются с отметкой прежних all-open правил; historical combat suites используют явно именованную внутреннюю factory.

[REG-173/184/185 и Play Mode evidence](Docs/review/P2.3d/validation.md). Natural replay/проходимость — P2.3e; physical iPhone, device QA/G2, TestFlight и balance approval этим PR не закрываются.


## P2.3e: production replay и восстановление

[Command scripts, traces, outcomes и acceptance matrix](Docs/review/P2.3e/validation.md). Saved production factory, 150 Gold/20 HP, публичные команды: A (FLAME→TIDE→GALE) и B (GALE→TIDE→FLAME) дважды дают **Defeat на волне 5, tick 2246**, HP0/Kills13; Gold34 и21 соответственно. Stone route: Defeat5/tick2205/Gold60/Kills12. Неисполненный суффикс после6 не дорисован.

VERIFIED: детерминизм целых traces и файлового replay; Steam intrinsic4/pair5 в A, Storm intrinsic4/pair5 в B; экономика с обычными ценами/refund, accepted Upgrade и repeated Sell; реальные меню/controllers и isolated filesystem, pending/confirmed3, failed-save restart, Combat4 kill+proc rollback, schema1/2/legacy hybrid army и native↔legacy backup. [Результаты](Docs/review/P2.3e/replay-summary.json) и реальные Play Mode кадры отделены от исторических fixtures.

FAIL/BLOCKED acceptance: в обоих scripts ранний Defeat, нет after6, второй пары/гибрида в одном забеге и native Combat7 rollback. Это не доказательство невозможности выиграть другими стратегиями. Это историческое ограничение P2.3e; P2.3e.1 нашёл natural Victory8 обоих стартов и закрыл late acceptance без изменения gameplay/configs. После review и merge #32 технический P2.3 **DONE**; исходные отчёты сохранены; physical iPhone, IL2CPP/Metal player, device QA/G2, баланс, ART approval и TestFlight отдельно.


### P2.4b — Domain способности (#36)

`BattleSimulation.CheckCastAbility` проверяет команду read-only, `CastAbility` синхронно повторяет validation и захватывает живые цели inclusive radius в порядке EnemyId. «Печать Разрыва»: damage120/radius1.5/cooldown600CombatSteps, initially Ready; armor/Crack учитываются, Gust/status/reaction не применяются. Step и Cast используют один death/reward/completion handler; cast не advance tick. `AbilityCastEvent` и optional ability source в `DamageResolvedEvent` сохраняют прежние AttackEvent/call sites и общий sequence текущего tick.

**Production/public factories остаются ability-disabled.** Enabled setup доступен только internal Domain fixture для REG190–197. Enabled Export/Restore/validation явно unsupported до #37, чтобы не потерять cooldown/sequence через старый checkpoint. Текущие saves/schema3, UI и старая wave8 сохранены; schema4/UI/boss/новый content реализуются отдельно в #37–40. [Контракт/план](Docs/P2.4A_IMPLEMENTATION_PLAN.md), [проверки и ограничения](Docs/review/P2.4b/validation.md).

### P2.4d — UI способности (#38)

AbilityController/preview/Confirm/Cancel, Ready/cooldown, одноразовый lease и Steps-before-intent используют production controllers и Domain validation. Общий owner guard защищает callbacks/API/Retry; mouse/touch dispatcher поглощает UI/held/secondary pointers. Четыре event streams очищаются после каждого Step/Cast в finally; bounded ability VFX использует captured positions и замораживается Pause. Restore очищает UI/VFX/intents.

**Production остаётся ability-disabled.** Enabled UI — только internal exact-ID `synthetic-p24-ability-v1` fixture; MainMenu/production whitelist его не принимают. Boss/final mission — совместная активация #39, natural integration #40. [Спецификация/REG204–208](Docs/P2.4D_ABILITY_UI.md), [полные gates, реальные wide/narrow Play Mode кадры, Console и review](Docs/review/P2.4d/validation.md). Editor synthetic test clock не подтверждает physical iPhone/touch/safe area/background/IL2CPP/Metal/performance/G2/ART. Self-merge/release/TestFlight не выполняются.

### P2.4e / #39 — R3, Review

Новый `eight-wave-ability-boss-v1`: ability и rift-warden восьмой волны включаются совместно; прежние saves продолжают старые правила/ID. Добавлены bounded multi-group schedule, boss notice/HP/armor и final schema4 routing. **R3 Editor acceptance VERIFIED:** natural Victory обоих стартов, четыре coverage counters, Victory IO/Retry/terminal Continue и34реальных кадра; выбран armor5 из разрешённого набора. [Scope](Docs/P2.4E_RIFT_WARDEN.md) · [Evidence и точные gates](Docs/review/P2.4e/validation.md). Не готово к merge/release; #39 не закрывается.

Доработка PR #69: расширены все ordered choices и законные стратегии, лучшие попытки FLAME/GALE оставляют boss154/68 HP. **Draft / BLOCKED**, Victory assertions не ослаблены; EditMode1016/1018, PlayMode56/58, graphical1/3. Новые26 Play Mode кадров и точные лимиты поиска — [R2 evidence](Docs/review/P2.4e/revision-2/validation.md). Старый FAIL evidence сохранён; Refs #39 / Refs #40, без merge/release/TestFlight.

**Актуальный R3 итог PR #69:** выбран1000HP/armor5. Static38/38, EditMode1048/1048, PlayMode58/58, graphical3/3 PASS; failed/skipped/inconclusive0. [Матрица/выбор/34кадра/persistence/границы](Docs/review/P2.4e/revision-3/validation.md). R1/R2 выше — история; G2/device/ART/#40 отдельно, без self-merge/release/TestFlight.


### P2.4f / #40 — draft, acceptance BLOCKED

PR #69 merged `a9a9ae4`, production boss1000HP/armor5 сохранён. [Новая интеграционная проверка](Docs/review/P2.4f/specification.md) добавляет четыре-stream traces/HP-Gold accounting, file/menu/Retry и Combat7–8 rollback обоих стартов. Обязательный same-run Victory с четырьмя positive reactions пока FAIL: конечный поиск20000×2 не нашёл winning coverage. Это не доказательство непроходимости. Точные gates/кадры/ограничения — [P2.4f evidence](Docs/review/P2.4f/validation.md); исторические evidence сохранены. G2/device/ART/release отдельно.


**PR70 / P2.4f — целевая revision2, BLOCKED:** один новый pass обеих F/T/G histories, ранние upgrades и разные final armies:99992wave outcomes+4fullNewGame,0Victory. Лучшие bossHP376/434/376/369; баланс1000/5 и REG214 неизменны. Existing trace/file/menu/rollback matrix и old inputs сохранены. Full static38/38,Edit1075/1077(2mandatory FAIL),Play60/60,Visual5/5. [Результаты/границы/следующее решение](Docs/review/P2.4f/revision-2/validation.md).


### P2.4f revision3 — winning production integration

По делегации владельца выбран boss600HP/armor5 для нового `eight-wave-ability-boss-v2`; v1/1000/5 и старые saves сохраняют прежние правила. [Матрица, экономика и timing](Docs/review/P2.4f/revision-3/decision.md). Оба старта дают Victory в том же run с ability kill, boss kill и всеми четырьмя positive Steam/Storm pair/intrinsic cells. Полная trace/file/menu/failed-save/Retry/Combat7–8 matrix повторена на winning routes. [Gates,114 реальных кадров и независимое review](Docs/review/P2.4f/revision-3/validation.md). Числа выбраны в делегированном scope; human G2/device/ART/release отдельно. PR70 передаётся на повторный review, self-merge не выполняется. Прежние BLOCKED записи выше — история v1.


## QA.1 — локальная iOS сборка (#42)

[Спецификация и команды export/build/install/launch](Docs/QA1_IOS_BUILD.md). `python3 Scripts/export-ios.py --version 0.1.0 --build-number 42` требует чистый committed checkout и iOS Build Support для Unity6000.3.28f1; временно закрепляет IL2CPP/ARM64/Metal, проверяет sourceSHA и неизменность исходников. Signing выполняется локально с существующими настройками Xcode, credentials в git не добавляются. [Актуальные проверки и ограничения QA.1 revision2](Docs/review/QA.1/revision-2/validation.md). Physical device acceptance не выводится из Editor/tooling PASS.

## ART.2a.1 — читаемость художественного эталона

Shade за FLAME получает локальный occluded silhouette cue; общий EnemyHealthBarView разносит пересекающиеся HP-полосы в Battle и ArtReference с сохранением ratio/anchor. В ArtReference FlameStrikeView показывает летящую слоистую головку с коротким хвостом: 6 тиков полёта и 5 тиков impact/затухания. Enemy position/HP/death читаются из authoritative snapshots с visual delay 6 тиков; Domain damage остаётся мгновенным. HP имеют приоритет над VFX. Актуальны [контракт снаряда](Docs/ART2A1_PROJECTILE.md) и [новый before/after пакет](Docs/review/ART.2a.1/projectile/README.md). Production Battle пока сохраняет generic beams; это не полный production VFX.1. [Контракт/регрессии](Docs/ART2A1_READABILITY.md), [новые before/after и ограничения](Docs/review/ART.2a.1/README.md). Физический iPhone art/performance остаётся отдельным #43.


## ART.2b — отдельный iOS art profile (#43)

`python3 Scripts/export-ios.py --profile art-reference --version 0.1.0 --build-number 44` экспортирует только актуальную ArtReference/TestWave в отдельный `Builds/iOS/art-reference/0.1.0-44`. Production default и его Bootstrap→MainMenu→Battle/content v2 validation сохранены. Receipt различает purpose/profile/scenes/scenario/source/version; копия находится в player Data/Raw. Signing выполняется существующим локальным QA.1 workflow.

Явный art-profile receipt активирует изолированный device harness в ArtReference; scenario задаётся process environment `VEILWARD_ART2B_SCENARIO=normal|front|side|behind|dense` (default normal). В средах, передающих managed args, поддержан также `-art2b <scenario>`. Normal — настоящий saved combat; остальные — подписанные synthetic placements/HP. Default sampling:5s warmup +30s,3повтора; GUID run directory + completion manifest исключают смешивание прерванных запусков. `Scripts/analyze-art2b.py <run-directory>` пересчитывает raw intervals/доступные CPU/GPU counters и Unity allocated/reserved memory; native resident memory и display-present timing этим не подтверждаются. [Scope/scenarios/границы](Docs/ART2B_DEVICE_PROOF.md). Device acceptance/budgets до фактического evidence не заявляются.
