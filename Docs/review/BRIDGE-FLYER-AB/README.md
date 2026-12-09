# Летуны на Мосту · проверка четвёртой волны

База `main` · `0a38eb7`. [Спецификация BRIDGE-FLYER-01](../../BRIDGE_FLYER_AB.md)

## VERIFIED

### Сравнение при ×1 без Печати Разрыва

Все прогоны начали с 12 ОЗ Сердца и 50 свободного золота. На площадках `(-4,-1)`, `(-2,-1)`, `(2,1)` стоят три башни Камня L1 за 270 золота или Камень, Ветер, Камень L1 за 260. Расстановка, уровни, стихии и таймеры башен совпадают в каждой паре. Тест подавал штатному контроллеру 30 тиков на секунду симуляции. Время заканчивается с последним убийством или утечкой.

| Расстановка | Волна | Тени | Летуны | Бронированные Тени | Потеря ОЗ | Остаток ОЗ | Время |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Камень · 270 | Исходная | 2 | 0 | 0 | 2 | 10 | 19,93 с / 598 тиков |
| Камень · 270 | С Летунами | 0 | 1 | 0 | 1 | 11 | 15,37 с / 461 тик |
| Камень + Ветер · 260 | Исходная | 2 | 0 | 1 | 4 | 8 | 21,20 с / 636 тиков |
| Камень + Ветер · 260 | С Летунами | 0 | 0 | 0 | 0 | 12 | 19,37 с / 581 тик |

В трёх столбцах врагов показаны только дошедшие до Сердца. Камень пропустил одного Летуна, а смешанная расстановка удержала все семь целей. На исходной волне у смешанной расстановки на одну башню Камня меньше, и она пропустила бронированную Тень. Вывод касается этих трёх площадок и двух расстановок.

Сначала проверены 7 значений ОЗ и 6 скоростей на пяти башнях, затем 14 наборов из трёх и четырёх площадок. Для трёх башен дополнительно проверены 455 сочетаний площадок с ОЗ 41/50/56 и скоростями 3,2/3,6/4,0, до шести порядков Камня и Ветра на подходящих наборах. На выбранных площадках при скорости 3,6 все три проверенных значения ОЗ дали те же утечки. Взято среднее значение 50 ОЗ. [Числа последней серии](reports/layout-probe.txt)

### Ворота и мост в Play Mode

Кадры 1637×913 сняты штатной камерой Battle с её светом и масштабом. Парные кадры сняты на одинаковых тиках 57 и 155. У Летуна узкая маска, крылья и поднимающийся хвост. У бронированной Тени широкие наплечники и наземный шаг. На пролёте виден просвет между Летуном и дорогой. В плотной группе у поворота возможны короткие перекрытия. Клип составлен из кадров 145–175 через тик и воспроизводится со скоростью 15 кадров/с.

| Расстановка | Исходная волна | Волна с Летунами |
| --- | --- | --- |
| Камень | [Ворота](frames/original-heavy-gate.webp) · [Мост](frames/original-heavy-bridge.webp) | [Ворота](frames/flyer-v1-heavy-gate.webp) · [Мост](frames/flyer-v1-heavy-bridge.webp) |
| Камень + Ветер | [Ворота](frames/original-mixed-gate.webp) · [Мост](frames/original-mixed-bridge.webp) | [Ворота](frames/flyer-v1-mixed-gate.webp) · [Мост](frames/flyer-v1-mixed-bridge.webp) |

В регрессии инспектора тап сделан по видимому крылу на пролёте. Область выбора следует за положением и наклоном спрайта. Проверены имя Flyer и смена языка на «Летун» при открытом инспекторе. Штатная панель инспектора может перекрывать Летуна около середины экрана. Кадры сравнения силуэтов сняты при закрытой панели.

[Движение на пролёте](frames/flyer-bridge-motion.mp4) · [Подсказка](frames/flyer-v1-mixed-preparation-ru.webp) · [Инспектор](frames/flyer-v1-mixed-inspector-ru.webp)

Исходник Летуна — [оригинальные контуры, нарисованные Codex для VEILWARD](../../../ArtSource/InkAndLanterns/render_flyer.py), 9 декабря 2026 года. Внешних изображений и моделей в исходнике нет. Повторный рендер дал побайтно те же три PNG 192×192. Импорт ASTC 6×6 для iPhone, ссылки на слои и prefab проверены в Unity. Материалы, глубина и stencil-проход используются из существующей линейки «Чернила и фонари».

### Сохранения и повтор

В Play Mode проверены основной чекпойнт и резервная копия, маркеры доступа к Мосту и Обсерватории и рекорд Моста. После всех четырёх прогонов, повторной подготовки и возврата в меню список файлов кампании и их байты совпали. Обычная кнопка «Продолжить» осталась доступна. Тестовый результат закрывает волну и позволяет повторить пресет. Штатный ID Моста, каталог кампании и схема сохранения совпадают с `main`.

### Запуск в Unity Editor

Запустите один пресет из корня проекта в новом процессе редактора. После открытия сцены `Assets/_Game/Scenes/Bootstrap.unity` нажмите Play. В Battle нажмите «Начать волну» и оставьте скорость ×1. Для измерения из таблицы сохраните постановку башен и не применяйте Печать Разрыва.

```bash
unity open "$PWD" --wait --build-target iOS --args="-veilward-bridge-flyer-ab original-heavy"
unity open "$PWD" --wait --build-target iOS --args="-veilward-bridge-flyer-ab flyer-v1-heavy"
unity open "$PWD" --wait --build-target iOS --args="-veilward-bridge-flyer-ab original-mixed"
unity open "$PWD" --wait --build-target iOS --args="-veilward-bridge-flyer-ab flyer-v1-mixed"
```

Команды запускаются по одной. «Повторить» на экране результата возвращает текущий пресет к исходной подготовке. Чтобы увидеть другой пресет, запустите редактор заново с другим параметром.

Холодный запуск `flyer-v1-mixed` проверен из Bootstrap. Открылась подготовка 4-й волны с подсказкой, 12 ОЗ, 50 золота и ×1. Бой через обычный цикл кадров завершился на тике 581 с 7 убийствами, 12 ОЗ и 165 золотом. Последовательность применений Печати осталась 1, консоль показала 0 ошибок.

### Static

38/38 тестов скриптов. Проверены версия Unity, пакеты, `.meta`, GUID и Assembly Definitions. [Отчёт](reports/Static.txt)

### EditMode

1488/1488 тестов, включая REG214, сравнение расписания, попадание каждой башни по Летуну и настройки импорта. Пропусков и inconclusive нет. [XML](reports/EditMode.xml.gz)

### PlayMode

Финальный полный прогон из переднего плана Editor прошёл 198/198. Ошибок, пропусков и inconclusive нет. Точки тапа по крылу оказались в 48,3 px от проекции маршрута в обоих пресетах с Летунами. Независимое ревью подтвердило исправление. [Финальный XML](reports/PlayMode.xml.gz)

В первом полном запуске старый тест `Ar2b03` вызвал приватную фабрику через reflection с устаревшим числом аргументов. После перехода на типизированный API с той же конфигурацией полный набор прошёл 198/198. Первый полный прогон после правки тапа дал 196/198. Целевой тест прошёл, две штатные проверки завершились на таймауте удаления эффекта и на незавершённом переходе громкости. Их assertions сохранены. [Диагностический XML](reports/PlayMode-timing.xml.gz)

### Команды Quality Gates и пересборки вида

Unity 6000.3.28f1, macOS arm64, цель iOS. Графический PlayMode использовал Metal и штатный Burst. Первый пробный EditMode прервался в компиляторе Burst до выдачи XML. Полный EditMode запущен с отключённой компиляцией Burst только для процесса Editor.

```bash
editor=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
report="$PWD/TestResults/BridgeFlyer"
mkdir -p "$report"
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
"$editor" -batchmode -nographics --burst-disable-compilation -projectPath "$PWD" -buildTarget iOS \
  -runTests -testPlatform EditMode -testResults "$report/EditMode.xml" -logFile "$report/EditMode.log"
unity_app=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app
caffeinate -dis open -W -a "$unity_app" --args -projectPath "$PWD" -buildTarget iOS \
  -runTests -testPlatform PlayMode -testResults "$report/PlayMode.xml" -logFile "$report/PlayMode.log" \
  -screen-width 1600 -screen-height 900
python3 Scripts/verify_unity_test_results.py "$report/EditMode.xml"
python3 Scripts/verify_unity_test_results.py "$report/PlayMode.xml"
git diff --check origin/main
```

Для повторной съёмки кадров достаточно целевого PlayMode.

```bash
VEILWARD_BRIDGE_FLYER_CAPTURE_DIR="$report/frames-reviewed" caffeinate -dis "$editor" \
  -projectPath "$PWD" -buildTarget iOS -runTests -testPlatform PlayMode \
  -testFilter FlyerComparison_RecordsMatchedWaveAndLeavesCampaignUntouched \
  -testResults "$report/flyer.xml" -logFile "$report/flyer.log" -screen-width 1600 -screen-height 900
```

```bash
python3 ArtSource/InkAndLanterns/render_flyer.py Assets/_Game/Art/Sprites/InkAndLanterns
unity run "$PWD" -- -nographics -buildTarget iOS \
  -executeMethod Veilward.Editor.InkBattleArtBuilder.ImportAndBindFlyer
```

## NOT VERIFIED / BLOCKED

Финальная проверка читаемости на физическом iPhone отложена до prerelease QA #53/#54/#55. Версия с Летунами доступна в изолированном тесте Моста.
