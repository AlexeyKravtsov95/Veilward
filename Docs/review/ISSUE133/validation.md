# Issue #133 — Центровка башни на строительной плите

- **Issue:** [#133](https://github.com/AlexeyKravtsov95/Veilward/issues/133)
- **Branch:** `fix/133-tower-slab-centering` (от `origin/main` `77c8905`)
- **Regression contract:** `TOWER-CENTER-01`, `TOWER-CENTER-02` в [Docs/REGRESSION.md](../../REGRESSION.md)
- **Окружение:** Unity `6000.3.28f1 (8f082d2fe476)`, URP `17.3.0`, штатная ортографическая камера `Battle.unity` (`pos = (-2.2, 10.6, -13.6)`, `lookAt = (-0.5, 0.18, -0.15)`, `orthoSize = 5.45`), нативный GameView `1600×720` (`aspect = 2.2222`).

---

## 1. Причина смещения и исправление

- Строительная плита `InkFlameFoundation.asset` стоит по центру клетки на плоскости острова `y = -0.065`; её верхняя грань (`top = 0.413u`, экранная глубина `33.25 px` при `1600×720`) находится на высоте `y = +0.102` (`localY = 0.167`).
- Ранее во всех 6 `Ink*View` (`InkFlameView`, `InkTideView`, `InkGaleView`, `InkStoneView`, `InkSteamView`, `InkStormView`) дочерний `Billboard` оставался в `(0, 0.167, 0)`, тогда как `spritePivot` у 2.5D-спрайтов оснований равен `(0.5, 0.03)` — это **передняя нижняя кромка** 2.5D-основания, а не центр его опорного пятна. Из-за этого всё пятно контакта уходило в заднюю половину плиты, оставляя спереди ~`16.5–18 px` пустой тёмной плиты.
- Добавлен zero-alloc helper `InkTowerAlignment.AlignBillboard(...)` ([InkTowerAlignment.cs](../../../Assets/_Game/Scripts/Presentation/InkTowerAlignment.cs)), вызываемый из `Face(Camera)` всех 6 `Ink*View`: `Billboard` остаётся на высоте верхней грани плиты (`localY = 0.167`, без Z-отсечения плитой), но сдвигается вперёд вдоль горизонтальной проекции `-forwardXZ` камеры на `BaseContactForwardOffset = 0.28u` (`< 0.413u`, с нулевым поперечным дрейфом по `camera.right`). Повторный `Face(Camera)` идемпотентен, `Advance()` не двигает `Billboard`, а масштабирование `CellSize` сохраняется автоматически.
- Domain, сетка 12×8, префабы/GUID, баланс, сохранения (`schema 4`), `Battle.unity` и Render Pipeline не изменялись.

---

## 2. Кадры до и после (`1600×720`, одинаковая камера)

Камера на всех кадрах: `1600×720`, `aspect = 2.2222`, `orthoSize = 5.4500`, `pos = (-2.200, 10.600, -13.600)`.

| Сценарий | До правки | После правки |
|---|---|---|
| **FLAME предпросмотр на `(1, 1)`** (внутренний угол верхнего поворота) | [before-01-flame-preview-1600x720.png](before-01-flame-preview-1600x720.png) | [after-01-flame-preview-1600x720.png](after-01-flame-preview-1600x720.png) |
| **FLAME L1 после установки на `(1, 1)`** | [before-02-flame-placed-1600x720.png](before-02-flame-placed-1600x720.png) | [after-02-flame-placed-1600x720.png](after-02-flame-placed-1600x720.png) |
| **FLAME L2 на `(1, 1)`** | — | [after-03-flame-l2-1600x720.png](after-03-flame-l2-1600x720.png) |
| **FLAME L3 на `(1, 1)` + FLAME L1 на прямом участке `(-3, -1)`** | — | [after-04-flame-l3-and-straight-1600x720.png](after-04-flame-l3-and-straight-1600x720.png) |
| **Второе семейство GALE на `(1, 1)` и прямом участке `(-3, -1)`** | — | [after-05-gale-corner-and-straight-1600x720.png](after-05-gale-corner-and-straight-1600x720.png) |

---

## 3. Результаты проверок

### VERIFIED

- **Static checks (`./Scripts/run-static-checks.sh`):** PASS — `38 / 38` Python unittest + `Static Unity checks: PASS (version, packages, .meta, GUID, Assembly Definitions)`.
- **Git diff whitespace/conflict check (`git diff --check`):** PASS (exit 0).
- **EditMode suite (`./Scripts/run-edit-mode-tests.sh`):** **1395 / 1395 PASS** (`Failed: 0`, `Inconclusive: 0`, `Skipped: 0`), включая новый регрессионный тест `InkBattleArtTests.Issue133_AllSixInkFamiliesCenterBaseContactOnSlabTopFaceAcrossGrid` (проверен красный провал до правки и зелёный PASS после правки по всем 6 семействам × L1–L3, разным клеткам сетки и масштабу `CellSize = 0.5`).
- **PlayMode suite (`./Scripts/run-play-mode-tests.sh`):** **140 / 140 PASS** (`Failed: 0`, `Inconclusive: 0`, `Skipped: 0`), включая новый регрессионный тест `BattlefieldHybridPlayModeTests.Issue133_TowerBaseCenteredInPreviewPlacedUpgradesStraightAndSecondFamily` (FLAME предпросмотр, L1, L2, L3 на `(1, 1)`, прямой участок `(-3, -1)` и второе семейство `GALE`).
- **Unity Console (Play Mode захват кадров):** `0` errors.

### NOT VERIFIED / BLOCKED

- **Физические устройства (Android TECNO Spark 40 / iPhone):** в рамках PR #133 не тестировались; проверка выполнена в Unity Editor Play Mode (`1600×720`) и автотестах.
- **Unity CI (self-hosted macOS runner):** остаётся вне автоматического PR-контура.
