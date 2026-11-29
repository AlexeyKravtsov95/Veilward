# ART.REWORK.0c — контекстные клетки и основания

Refs #105, Refs #102, Refs #45. [Спецификация](../../ART_REWORK_0C_BUILD_CELLS.md).

## VERIFIED

- В обычной Preparation и Combat поле свободно от постоянных отметок. Плашка фазы в свободной Preparation предлагает тапнуть клетку. Build drawer показывает плоские штрихи свободных клеток и золотые углы выбранной. Башни и дорога обозначают занятые и недоступные клетки своей геометрией. В карточке построенной башни остаются углы выбранной клетки и дальность.
- Все 96 координат и их проекции совпали с [baseline ART.4](../ART.4/reports/before-geometry.json). Runtime проверил тапы по всем 96 центрам через production pointer dispatcher и EventSystem. Все 81 свободная клетка открыли drawer без изменения снимка боя. Два полных детерминированных replay FLAME/GALE сохранили прежние хеши. Проверки включают blocked/path/outside, locked/poor, смену клетки, покупку, отмену, Upgrade/Sell, modal guards, Pause/background, Continue и выгрузку.
- Основания 18 определений касаются верхней плоскости острова на Y = −0.065. Их опорные вершины остаются внутри клетки при обратной проекции камеры. Основания пяти семейств ART3 используют прежние меши и центр, визуальная привязка опущена к острову. Для FLAME исходные спрайты, экранная точка опоры и muzzle сохранены. Новый меш основания шириной 0.90 содержит 38 треугольников и использует существующую палитру ART1. Углы показывают footprint шириной 0.96. Preview всех шести L1 используют те же production модели.
- Удалён 81 постоянно активный socket renderer, суммарно 11 016 треугольников. В idle/Combat разметка стройки даёт 0 активных renderers. В открытом drawer на пустом поле один renderer несёт 80 штрихов, второй — углы выбранной клетки. Вместе 176 треугольников, один существующий материал и два переиспользуемых меша. Замена выбранного семейства создаёт одну модель preview, текущая модель переиспользуется при повторном выборе. На потоке Editor после прогрева 1000 проверок доступности и 1000 пересборок mesh при смене клетки дали по 0 managed bytes в компоненте разметки. [Замеры](play/events.tsv)
- Две последовательные генерации совпали между собой для Battle, трёх FLAME prefabs, общего меша и всех пяти meta. В сохранённой Battle у двух Text остались исходные значения неактивного Best Fit Max Size, которые Unity нормализует при сохранении. Сериализованные камера, HUD, EventSystem и остальные ссылки защищены сравнением с main. [Roundtrip](reports/roundtrip.json)
- Static 38/38, EditMode 1327/1327, PlayMode 112/112. В финальных Unity suites ноль failed, skipped и inconclusive. Компиляция, проверка GUID/meta и `git diff --check` прошли. В первом PlayMode прогоне новый тест попытался нажать кнопку до первого прохода UI layout. Выдержал кадр перед этим действием и повторил весь suite. [Static](reports/static.txt) · [EditMode](reports/EditMode.json) · [PlayMode](reports/PlayMode.json)
- Unity 6000.3.28f1, macOS arm64, Metal, iOS target, Play Mode Quality Mobile, Linear. Хеши сняты с транзитивных зависимостей production Battle/MainMenu/Bootstrap и применённой URP. В рабочем checkout присутствовали локальные изменения Mobile_RPAsset и трёх Graybox-материалов. Их хеши указаны в manifest, все четыре файла сохранены побайтно. [Render inputs](reports/render-inputs.json) · [Manifest](manifest.json)

## GameView

Кадры сняты с полного GameView в Play Mode. Видео H.264 длится 10.07 с, содержит 151 кадр и прошло полное декодирование. Прелюдия перед записью — первая волна новой игры с исходными 150 gold, одной FLAME и обычным production Update. Волна закончилась на tick 399 с 105 gold, 16 HP и одним убийством. На видео показаны выбор, locked/preview, Cancel, карточка башни, Upgrade, Sell, новая покупка и начало второй волны. Continue восстановил tick 399, 52 gold и построенную FLAME. [Видео](play/gameview.mp4) · [События и баланс](play/events.tsv)

| Состояние | Полный PNG |
| --- | --- |
| Обычная Preparation и тап по пути | [Preparation](play/01-idle-preparation.png) · [Path](play/02-invalid-path.png) |
| Свободная клетка и preview | [Drawer](play/03-build-drawer.png) · [Locked](play/04-locked.png) · [Preview и дальность](play/05-preview-and-range.png) |
| Отмена, покупка и занятая клетка | [Cancel](play/06-cancel.png) · [Built](play/11-built.png) · [Occupied](play/07-occupied.png) |
| Upgrade и Sell | [Upgrade](play/08-upgrade.png) · [Sell confirmation](play/09-sell-confirmation.png) · [Sold](play/10-sold.png) |
| Бой и восстановление | [Combat](play/12-combat.png) · [Continue](play/13-continue.png) |
| Три пары башен | [L1](families/adjacent-l1.png) · [L2](families/adjacent-l2.png) · [L3](families/adjacent-l3.png) |
| Отдельные preview L1 | [FLAME](families/preview-flame.png) · [TIDE](families/preview-tide.png) · [GALE](families/preview-gale.png) · [STONE](families/preview-stone.png) · [STEAM](families/preview-steam.png) · [STORM](families/preview-storm.png) |

Кадры families используют постановочный all-open fixture с 20 000 gold в начале и production моделями, картой, камерой и UI. Соседние пары размещены в (2,−3)/(2,−2), (−1,−1)/(−1,0), (−4,1)/(−3,1). [Сценарий постановки](families/events.tsv)

| Профиль | Ближняя клетка (3,3) | Клетка (−4,0) | Минимальная сторона кнопки drawer |
| --- | --- | --- | --- |
| 1600×900 | [PNG](profiles/baseline-drawer.png) | [PNG](profiles/baseline-center.png) | 129.73 pt |
| 1136×640, DPR 2 | [PNG](profiles/narrow-drawer.png) | [PNG](profiles/narrow-center.png) | 46.05 pt |
| 2556×1179, DPR 3, inset 132/63 | [PNG](profiles/modern-drawer.png) | [PNG](profiles/modern-center.png) | 58.95 pt |
| 2048×1536, DPR 2, inset 0/40 | [PNG](profiles/ipad-drawer.png) | [PNG](profiles/ipad-center.png) | 83.03 pt |

В каждом профиле фактические области ввода шести школ, Build и Cancel попали в safe area и прошли EventSystem raycast. Углы ближней клетки находятся за пределами drawer. Верхнее docking на modern оставляет выбранный footprint и HP открытыми и перекрывает верхний участок маршрута, как в существующей компоновке. [Измерения](profiles/events.tsv)

## Команды проверки

- `./Scripts/run-static-checks.sh` и `git diff --check`. [Static](reports/static.txt)
- `unity command script recompile` и `unity command script recompile_status`. [Compile](reports/compile.json)
- Полный EditMode через `unity command test run --timeout 600 -- --mode editor` с [обёрткой сохранения файлов](../UI.REWORK.1/tools/run_edit_with_snapshots.py). `RESULT_DIR` задан как `TestResults/ART105`. Полный PlayMode через `./Scripts/run-play-mode-tests.sh` в том же resident Editor. [EditMode](reports/EditMode.json) · [PlayMode](reports/PlayMode.json)
- Для roundtrip и списка зависимостей выполнить `unity command script eval -- --file Docs/review/ART.REWORK.0c/tools/RebuildCheck.cs` и аналогично `RenderInputs.cs`. Roundtrip идёт в Edit Mode, зависимости для захвата собраны в Play Mode.
- Для кадров временно поместить [драйвер](tools/BuildCellsCapture.cs) в `Assets/_Game/Scripts/Presentation/`. В Play Mode вызвать `Veilward.Presentation.BuildCellsCapture.Begin("play")`, затем `"profiles"` и `"families"`. Каждый этап сообщает о завершении своим `complete.txt` в `TestResults/ART105/capture/`. Драйвер использует временные изолированные слоты и снимает GameView в конце кадра. Видео записано непрерывно через AsyncGPUReadback и FFmpeg. При задержке в потоке повторяется текущий кадр. Версия драйвера для итоговой съёмки пар меняет только их координаты по сравнению с версией для play и profiles.
- Read-only проверка `./Docs/review/ART.REWORK.0c/verify_delivery.py --decode-video` проверяет integrity, тестовые receipts и защищённые inputs без запуска Unity. Флаг `--require-capture-inputs` требует четыре локальных файла со съёмки и разрешённые Unity package cache inputs. Обычный запуск допускает канонические байты из Git и сообщает число доступных файлов кеша. Полный Editor/device rerun выполняется отдельно.

## NOT VERIFIED / BLOCKED

Физический iPhone/iPad, системный touch/background и native performance отложены до prerelease QA #53/#54/#55. Визуальная приёмка остаётся за независимым review и владельцем.
