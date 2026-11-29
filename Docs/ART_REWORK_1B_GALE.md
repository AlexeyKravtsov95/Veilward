# ART.REWORK.1b — рисованный GALE L1–L3 («Чернила и фонари»)

Refs #111, Refs #44, Refs #100.

## Scope и художественное направление

Три production уровня башни GALE («Ветряной талисман») в утверждённом стиле B «Чернила и фонари» (выразительные тушевые контуры, индиго и нефрит, светлые мятно-воздушные блики в тон снаряду GALE, кремовая ритуальная бумага `ofuda`, коралловые печати и сдержанная античная бронза/золото):

- **Персонаж и силуэт:** выразительный дух-хранитель ветряного талисмана с читаемым лицом, перьевыми крылышками-прядями и складным веером рядом со святилищем ветряных печатей. Собственный характер и крупная форма (не перекрашенный FLAME/лис, не копия звонницы/колокола TIDE и не прежний абстрактный столб с кольцом). Ветер читается формой (бумажные печати, ленты, крыловидные свесы и веер) без текста и цветового отличия.
- **Развитие крупных форм L1 → L2 → L3:**
  - **L1:** компактный каменный ветряной постамент с однопролётной индиго-деревянной рамой-аркой, белыми зигзагообразными бумажными подвесами `shide` и мятным воздушным завихрением; одиночный ромбовидный подвесной ветряной талисман-печать с коралловой руной и двумя лентами; юный подвижный дух ветра с перьевыми кисточками, воздушным шарфом и раскрытым складным веером.
  - **L2:** расширенное двухъярусное святилище ветра с крыловидными загнутыми нефритовыми свесами и боковыми резными стойками с подвесными бумажными печатями `ofuda`; широкий веерообразный ветряной талисман из трёх перекрывающихся печатей в нефритово-золотой оправе и двойных светящихся мятных лент; дух-хранитель ветра с перьевым нефритово-золотым гребнем, широкими крыловидными рукавами и большим расписным веером с коралловой спиралью.
  - **L3:** величественное ступенчатое ветряное святилище с двойной крыловидной нефритово-индиговой крышей с золотыми коньками, парными высокими знамёнами `ofuda` и распахнутым крылатым воздушным гребнем-аркой на вершине; парадный крылатый ветряной талисман-венец из пяти веерообразных печатей в золотом кольце со светящимся мятно-белым вихрем; старший церемониальный дух-хранитель с высокой крылатой перьевой короной, многослойной мантией, широким ореолом ветряных лент и золочёным веером.
- **Слоистая cutout-композиция:** каждый уровень состоит из трёх отдельных RGBA-спрайтов с чистыми альфа-краями и документированными pivots:
  1. `Gale{1..3}Shrine` (pivot `(0.50, 0.03)`) — ветряное святилище-рама и постамент (z = `0`).
  2. `Gale{1..3}Talisman` (pivot `(0.50, 0.50)`) — парящий ветряной талисман-печать с лентами в пролёте/над аркой святилища (z = `-0.015`).
  3. `Gale{1..3}Spirit` (pivot `(0.50, 0.05)`) — крылатый дух-хранитель ветра с веером на переднем плане (z = `-0.030`).
- **Анимация на общем presentation clock (`InkGaleView`):**
  - **Idle:** независимое лёгкое парение и ветряной крен талисмана (`TalismanIdlePeriod = 2.1 s`, вокруг центрального pivot) и сдержанное воздушное покачивание духа-хранителя (`SpiritIdlePeriod = 2.5 s`, сдвинутая фаза). Без пульсирования всего root; idle не порождает gameplay-событий.
  - **Реакция на выстрел:** запускается только реальным `AttackEvent` через `FlameModelBinding.ReactToShot(target)`: дух поворачивается в сторону цели (`Aim`), делает быстрый взмах веером (`RecoilDuration = 0.20 s`, согласовано со скорострельностью GALE), а талисман получает затухающий воздушный порыв-трепет (`GustFlareDuration = 0.30 s`).
  - Pause полностью замораживает обе части и часы, `Time.timeScale = 2` пропорционально ускоряет продвижение часов/поз, первый кадр после Resume не выдаёт скачка (`_skipNextDelta`).

## Архитектура, границы и рендеринг

- **Authoritative ID и узкое расширение:** используется существующий `TowerDefinitionId("gale")` и `level` (`1..3`). `BattleSceneController` получает опциональное сериализуемое поле `inkGaleLevels` (`InkGaleView[3]`); `FlameModelBinding` узко расширяется (`ConfigureInk(inkFlameLevels, inkTideLevels, inkGaleLevels, worldCamera)` с сохранением прежних перегрузок) без универсального фреймворка и без выбора по имени/цвету.
- **Fallback и защита старых контрактов:** при отсутствии `inkGaleLevels` или `worldCamera` (старые fixtures, `TestTower.prefab` без Ink-конфигурации) сохраняются прежние `galeLevels` (ART3 FBX) и graybox fallback. Прежние FLAME/TIDE/Shade/Warden спрайты и prefabs, ART3/4/5 FBX/prefabs, GUID, `.meta`, Domain, конфиги, баланс, экономика, волны, сохранения, камера, карта, UI flow и пакеты не изменяются.
- **Основание и preview:** `Gale1..3.prefab` переиспользуют существующий меш основания `Assets/_Game/Art/Models/InkFlameFoundation.asset` (38 треугольников, ширина `0.90`, материал `MAT_Art1_Surface.mat`) и приземляются на `BuildCellOverlay.IslandSurfaceY = -0.065`, соблюдая границы клетки PR #108. Preview L1 и построенная башня GALE L1 используют один production prefab/основание.
- **Muzzle и VFX:** `InkGaleView.Muzzle` расположен у видимой рабочей кромки веера духа (разворачивается вместе с `Aim`) и возвращается через `FlameModelBinding.ShotSource`. Существующий `BasicProjectilePool` (летящий вращающийся мятный полумесяц `BasicShotKind.Gale`, дуги попадания), статус `Gust`, реакции Storm и captured target position (включая lethal target removal) сохраняются без изменений и без задержки Domain-урона.
- **Бюджет, материалы и переносимость PNG (учёт P3 из #109):** 9 новых RGBA-спрайтов в `Assets/_Game/Art/Sprites/InkAndLanterns/` (≤ 512 px, trilinear, mipmaps с `mipMapsPreserveCoverage = true`, `alphaTestReferenceValue = 0.40`, iOS ASTC 6×6). Все 3 `SpriteRenderer` на башне используют единый существующий материал `Assets/_Game/Art/Materials/InkAndLanterns/Shrine.mat` (`Veilward/InkBattleSprite`, `_DepthWrite = 1`, `_StencilWriteMask = 64`). Новых шейдеров, материалов, Render Features и источников света нет. В `prepare_sprites.py` и `ArtSource/InkAndLanterns/delivery_hashes.json` разделены:
  1. строгая проверка SHA-256 поставленных PNG (`--check-hashes`),
  2. строгая byte-identical регенерация в заявленном окружении (`--check`, с фиксацией версий `Pillow`, `libjpeg_turbo`, `zlib` и раздельной диагностикой byte vs RGBA отличий),
  3. явный semantic RGBA режим (`--check-rgba`), который никогда не объявляется byte-identical PASS.
  Прежние 21 PNG (FLAME/TIDE/Shade/Warden) не перегенерируются.

## Риски

1. Читаемость лица духа ветра, веера/талисмана и различия крупных форм L1/L2/L3 на полном экране `1600×900` и узком `1136×640` рядом с FLAME и TIDE.
2. Потеря тонких альфа-краёв бумажных лент на mipmaps (митигация: толстые тушевые контуры, чистая деконтаминация края, `mipMapsPreserveCoverage = true`, `Cutoff = 0.40`, проверка реальных GameView PNG).
3. Перекрытия с HP, двумя значками статусов, соседними FLAME/TIDE, Shade и Стражем (stencil 64 ghost silhouette) или выход основания за границы клетки.
4. Несовпадение `Muzzle` с видимой точкой выстрела при `Aim` влево/вправо, скачок на первом кадре после `Resume` или утечки моделей/материалов при Upgrade/Sell/Continue/Combat rollback/New Game/unload.

## Регрессионные сценарии

| ID | Сценарий |
| --- | --- |
| AR1B-01 | Импорт 9 спрайтов GALE (`Gale{1..3}{Shrine,Talisman,Spirit}`): альфа, pivots `(0.50, 0.03)` / `(0.50, 0.50)` / `(0.50, 0.05)`, `mipMapsPreserveCoverage`, trilinear, ≤ 512 px, iOS ASTC 6×6; 3 prefab с общими `InkFlameFoundation.asset`, `MAT_Art1_Surface.mat`, `Shrine.mat`; устойчивые GUID, повторяемый rebuild и строгие delivery SHA-256 / versioned regeneration checks без изменения FLAME/TIDE/врагов. |
| AR1B-02 | `Battle.unity` привязывает `inkGaleLevels[3]`, сохраняя `inkFlameLevels`, `inkTideLevels`, Shade/Warden и fallback `galeLevels` при отсутствии Ink-конфигурации. `Gale1..3` и все 18 башен проходят grounded foundation / projected cell контракт PR #108. |
| AR1B-03 | Preview L1 и построенная GALE L1 используют один production prefab/основание; Upgrade L1→L2→L3, Sell, Continue, Combat rollback, New Game и выгрузка не оставляют старых моделей, копий материалов и активных binding. |
| AR1B-04 | `InkGaleView`: независимый idle (`Talisman` + `Spirit` без пульсирования root), реакция на реальный `AttackEvent` (`Aim` + взмах веера + порыв талисмана), `Muzzle` передаётся в `BasicProjectilePool` (`BasicShotKind.Gale`, `Gust`, captured lethal target), без beam и второго damage callback. Pause полностью замораживает обе части, x2 численно ускоряет продвижение часов/поз за сопоставимое время (~2×), первый кадр после Resume не даёт скачка. |
| AR1B-05 | Детерминированные production replay traces FLAME и GALE совпадают с baseline по событиям и исходу; GALE/Gust/реакции (вкл. Storm) и все 18 привязок работают. |
| AR1B-06 | Реальные полные GameView PNG (заработанный старт GALE + явно помеченный fixture L1–L3 рядом с FLAME и TIDE, preview/selected footprint, выстрел/impact/Gust, плотный бой с HP/badges/occlusion, Upgrade/Sell/Continue; 4 профиля экрана) и непрерывное Play Mode видео (idle, выстрел/попадание, Upgrade, Pause/Resume). Полные Static, compile, EditMode, PlayMode, roundtrip, diff и read-only verifier. |

Физические iPhone/iPad и native performance: **Deferred to prerelease QA #53/#54/#55**.
