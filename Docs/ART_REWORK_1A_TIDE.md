# ART.REWORK.1a — рисованный TIDE L1–L3 («Чернила и фонари»)

Refs #109, Refs #44, Refs #100.

## Scope и художественное направление

Три production уровня башни TIDE («Колокол прилива») в утверждённом стиле B «Чернила и фонари» (ручной рисунок, выразительные тушевые контуры, индиго и нефрит, светящиеся аквамариновые/водяные блики, сдержанная античная бронза и тёплое золото):

- **Персонаж и силуэт:** выразительный водяной дух — хранитель колокола прилива у открытого водяного святилища-звонницы. Собственное лицо, поза и силуэт (не перекрашенный FLAME/лис и не прежний 3D-цилиндр с каплей).
- **Развитие крупных форм L1 → L2 → L3:**
  - **L1:** компактная низкая каменная водяная чаша со светящейся водой, простая однопролётная деревянно-нефритовая арка-звонница, один компактный бронзовый колокол и юный водяной дух-хранитель с одной водяной лентой и простым ударником.
  - **L2:** расширенная двухъярусная арка с загнутыми нефритовыми свесами и боковыми каменными водостоками со струями светящейся воды, более крупный рельефный колокол с нефритовой патиной и дух-хранитель в широких рукавах с полумесяцем-гребнем и двойной водяной лентой.
  - **L3:** величественное ступенчатое водяное святилище с широкой чашей, двойной нефритово-индиговой крышей, распахнутым гребнем приливной волны / двойными водяными рогами над большим церемониальным бронзово-золотым колоколом, подвесными бирюзовыми фонарями и старшим хранителем в церемониальной мантии с волновым венцом и дугой прилива за плечами.
- **Слоистая cutout-композиция:** каждый уровень состоит из трёх отдельных RGBA-спрайтов с чистыми альфа-краями и документированными pivots:
  1. `Tide{1..3}Shrine` (pivot `(0.50, 0.03)`) — святилище и водяная чаша (z = `0`).
  2. `Tide{1..3}Bell` (pivot `(0.50, 0.90)` — верхняя проушина подвеса) — подвесной колокол прилива в открытом пролёте (z = `-0.015`).
  3. `Tide{1..3}Spirit` (pivot `(0.50, 0.05)`) — водяной дух-хранитель рядом со святилищем (z = `-0.030`).
- **Анимация на общем presentation clock (`InkTideView`):**
  - **Idle:** независимое плавное покачивание подвесного колокола (маятник вокруг верхнего pivot, период `3.2 s`) и сдержанное парение/покачивание духа-хранителя (период `2.6 s`). Без простого пульсирования всего root; idle не порождает gameplay-событий.
  - **Реакция на выстрел:** запускается только реальным `AttackEvent` через `FlameModelBinding.ReactToShot(target)`: дух поворачивается в сторону цели (`Aim`), делает короткий выпад-удар (`0.28 s`), а колокол получает затухающий звон-раскачку (`0.42 s`).
  - Pause полностью замораживает обе части и часы, `Time.timeScale = 2` ускоряет их вместе с остальной презентацией, Resume продолжает без скачка.

## Архитектура, границы и рендеринг

- **Authoritative ID и узкое расширение:** используется существующий `TowerDefinitionId("tide")` и `level` (`1..3`). `BattleSceneController` получает опциональное сериализуемое поле `inkTideLevels` (`InkTideView[3]`); `FlameModelBinding` расширяется узко (`ConfigureInk(inkFlameLevels, inkTideLevels, worldCamera)` с сохранением прежней перегрузки) без универсального фреймворка и без выбора по имени/цвету.
- **Fallback и защита старых контрактов:** при отсутствии `inkTideLevels` или `worldCamera` (старые fixtures, `TestTower.prefab` без Ink-конфигурации) сохраняется прежний `tideLevels` (ART3 FBX) и graybox fallback. Прежние ART3 FBX/prefabs, GUID, `.meta`, FLAME, Shade, Страж, остальные 5 семейств, Domain, конфиги, баланс, экономика, волны, сохранения, камера, карта, UI flow и пакеты не меняются.
- **Основание и preview:** `Tide1..3.prefab` переиспользуют существующий меш основания `Assets/_Game/Art/Models/InkFlameFoundation.asset` (38 треугольников, ширина `0.90`, материал `MAT_Art1_Surface.mat`) и приземляются на `BuildCellOverlay.IslandSurfaceY = -0.065`, соблюдая границы клетки PR #108. Preview L1 и построенная башня TIDE L1 используют один production prefab/основание.
- **Muzzle и VFX:** `InkTideView.Muzzle` расположен у устья колокола и возвращается через `FlameModelBinding.ShotSource`. Существующий `BasicProjectilePool` (летящая водяная капля TIDE, всплеск, рябь), статус `Wet`, реакции Steam/Storm и captured target position (включая lethal target removal) сохраняются без изменений.
- **Бюджет и материалы:** 9 новых RGBA-спрайтов в `Assets/_Game/Art/Sprites/InkAndLanterns/` (≤ 512 px, trilinear, mipmaps с `mipMapsPreserveCoverage = true`, `alphaTestReferenceValue = 0.40`, iOS ASTC 6×6). Все 3 `SpriteRenderer` на башне используют один существующий общий материал `Assets/_Game/Art/Materials/InkAndLanterns/Shrine.mat` (`Veilward/InkBattleSprite`, `_DepthWrite = 1`, `_StencilWriteMask = 64`). Новых шейдеров, материалов, Render Features и источников света нет.

## Риски

1. Читаемость лица духа, колокола и разницы L1/L2/L3 на реальном размере экрана 1600×900 и узком 1136×640.
2. Потеря альфа-краёв или «лестница» на mipmaps при уменьшении (митигация: чистый cutout, `mipMapsPreserveCoverage = true`, `Cutoff = 0.40`, визуальная проверка в GameView).
3. Перекрытия с HP, двумя status badges, соседним FLAME, Shade и Стражем (stencil 64 ghost silhouette) или выход основания за границы клетки.
4. Неверный muzzle offset или дрейф при флипе духа/раскачке колокола, утечки моделей/слушателей при Upgrade/Sell/Continue/New Game/unload.

## Регрессионные сценарии

| ID | Сценарий |
| --- | --- |
| AR1A-01 | Импорт 9 спрайтов TIDE (`Tide{1..3}{Shrine,Bell,Spirit}`): альфа, pivots, `mipMapsPreserveCoverage`, trilinear, ≤ 512 px, iOS ASTC 6×6; 3 prefab с общими `InkFlameFoundation.asset`, `MAT_Art1_Surface.mat`, `Shrine.mat`; устойчивые GUID и повторяемый rebuild. |
| AR1A-02 | `Battle.unity` привязывает `inkTideLevels[3]`, сохраняя `inkFlameLevels`, Shade/Warden и старый fallback `tideLevels` при отсутствии Ink-конфигурации. `Tide1..3` и все 18 башен проходят grounded foundation / projected cell контракт PR #108. |
| AR1A-03 | Preview L1 и построенная TIDE L1 используют один production prefab/основание; Upgrade L1→L2→L3, Sell, Continue, Combat rollback, New Game и unload не оставляют старых моделей, копий материалов и активных binding. |
| AR1A-04 | `InkTideView`: независимый idle (колокол + дух), реакция на реальный `AttackEvent` (поворот, удар, раскачка колокола), `Muzzle` передаётся в `BasicProjectilePool` (летящая капля, Wet, captured lethal target), без beam и лишнего урона. Pause замораживает обе части, x2 ускоряет, Resume продолжает без скачка. |
| AR1A-05 | Детерминированные production replay traces FLAME и GALE совпадают с baseline до/после; TIDE/Wet/реакции и все 18 привязок работают. |
| AR1A-06 | Реальные GameView PNG (earned TIDE + явно помеченный fixture L1–L3, рядом с FLAME, preview/selected footprint, выстрел/impact/Wet, плотный бой с HP/badges/occlusion, Upgrade/Sell/Continue; 4 профиля экрана) и непрерывное Play Mode видео (idle, выстрел/попадание, Upgrade, Pause, Resume). Static, compile, EditMode, PlayMode, roundtrip, diff и read-only verifier. |

Физические iPhone/iPad и native performance: **Deferred to prerelease QA #53/#54/#55**.
