# Как повторить MAP.REWORK.3

[Обзор](README.md) · [Профиль](REPORT.md) · [Художественные источники](../../../ArtSource/FinalIslands/README.md)

14.12.2026, macOS, Apple M4 Pro, Metal, Unity 6000.3.28f1, active build target iOS, отключена компиляция Burst. EditMode и сборщик работают с -batchmode -nographics. Графический PlayMode запускается в обычном Editor. Сценарии с записью используют 1600×720 и 1600×1000 через CampaignMenuTestUi.AtGameViewSizes. Дополнительные кадры одиночных сценариев используют текущий Game View. Конкретные размеры сохранены в изображениях.

## Ревизии

| Контроль | Версия |
|---|---|
| База origin/main после #198 | 623d3f9d7afc4a2bbe896f4652794323553a9f9e |
| Спецификация и съёмка без изменений игры | 7808e0da и e7d5f6cb |
| Архив, крепость и храм | ba664d4b, c600cbe3, 5c3f00ec |
| Полный EditMode и первый полный PlayMode | 62147262 |
| Третья волна на тике 100, повторный графический PlayMode | d061b278 |
| Занятые клетки у финиша и итоговый графический PlayMode | 373531e4 |

## Результаты

Числа относятся к отдельным запускам. Выборки пересекаются с полными наборами. Для каждого XML проверяются состав, положительное число выполненных тестов и отсутствие пропусков.

| Сценарий | Пройдено, ссылки на XML.gz |
|---|---|
| База, атрибуция и кадры | [1/1](tests/BaseBalance.xml.gz) · [1/1](tests/Base.xml.gz) |
| Архив, импорт и поле | [27/27](tests/ArchiveCheck.xml.gz) · [2/2](tests/ArchivePlay.xml.gz) |
| Крепость, импорт и поле | [31/31](tests/CrimsonCheck.xml.gz) · [2/2](tests/CrimsonPlay.xml.gz) |
| Три карты, импорт и итоговые кадры | [35/35](tests/FinalArt.xml.gz) · [2/2](tests/After.xml.gz) |
| Запись и новый процесс, затем чтение завершённой кампании | [4/4](tests/Cold-write.xml.gz) · [4/4](tests/Cold-read.xml.gz) · [1/1](tests/Cold-record.xml.gz) |
| Эпизоды, исходная крепость и штатная экономика | [8/8](tests/Events2.xml.gz) · [1/1](tests/CrimsonBase.xml.gz) · [1/1](tests/Regular.xml.gz) |
| Полный EditMode и первый графический PlayMode | [1697/1697](tests/EditMode.xml.gz) · [326/326](tests/PlayFirst.xml.gz) |
| Повторный PlayMode и дополнительная проверка Сердца | [326/326](tests/PlaySecond.xml.gz) · [1/1](tests/Occupied.xml.gz) |
| Итоговый графический PlayMode, 197,53 с, включая дополнительную проверку | [327/327](tests/PlayMode.xml.gz) |

[Статические проверки](tests/static.txt) · [Выдержки из восьми запусков сборщика и ValidateProject](tests/rebuild.txt) · [Первый манифест](tests/round-1.sha256) · [Второй](tests/round-2.sha256).

В первом запуске запись обычной третьей волны на тике 200 успела сработать только на карте 8. Снимки всех трёх карт сделаны заново на тике 100. В d061b278 изменено только условие записи этого кадра. Перед вторым полным PlayMode восстановлены исходные байты общих сцен, материалов и префабов, которые пересериализовал EditMode.

## Сценарии записи

- [FinalIslands](../../../Assets/_Game/Tests/PlayMode/FinalIslandTests.cs) открывает все узлы на временном профиле. Два маршрута через одноэкранное меню охватывают профиль 1 → 8 → 9 → 10 → 1 и переходы с 7. Стартовый баннер закрывается. [FillField и RecordMap](../../../Assets/_Game/Tests/PlayMode/DayIslandTests.cs) записывают синтетические касания по проекции центра клетки, фактическое основание и повторно выбранный ID. Для full в копии слота установлено 7000 золота, для четырёх гибридов L3 — 3000. Контур HUD, ввод и габариты над клетками в SVG схематичны. Точные координаты в CSV.
- Для кадров шестой волны SetPending ставит выбор после 3/6. Затем касание, принятие, переход и Continue, waveIndex 5 и 1200 золота в копии. Расстановка по FinalWave от Flame до Stone циклически, четыре башни на 8 и 10, семь на 9. Пауза при ×1 на тике 180, Печать на тике 210, на 9 — на 290 для синхронизации с ×2. Время подаёт AdvanceFrame с шагом 1/30 с, обычные часы остановлены. Изображения wave300 и fast300 соответствуют одному тику. Серия turn, finish и leak снята на первой волне без башен. На настиле до конца пути менее 0,55 единицы.
- Видео — шестая волна ×1. Каждый третий тик с 123 по 360, 80 JPEG из Game View, H.264 без звука, 10 кадров/с. Это покадровая запись, по ней нельзя судить о частоте кадров устройства.
- [FinalColdSlotsAndResults](../../../Assets/_Game/Tests/PlayMode/FinalCampaignTests.cs) повторяет штатные покупки и Печать по ведущей цели с тика 120 при доступности. Первая подготовка настоящая. Три стадии сохранения на карту, затем в новом процессе Continue, Retry и Next либо карта. Обычная экономика на протяжении всех шести волн. В пятой волне карты 10 после улучшения первой башни покупается Tide (4,0). Первые девять побед для оценки 30/30 предварительно записаны в профиль финала. Для неполного результата, переигровки и отказов записи использованы отдельные существующие тесты LastSealMissionPlayModeTests на v1.
- FinalArchiveStorm, FinalCrimsonSealTiming и FinalWardenIsNotLastEnemy — специальные слоты с 7000 золота после SetPending. На 8 waveIndex 4, Breach и одна Storm L2 (−3,0) после продажи партнёра. При Pact в исходном опыте первого перехода между ветвями не было, Pact остался в контрольном бою HYBRID.3. На 9 waveIndex 5, Gift и пять Gale/Stone L2 от (−2,0) до (2,0). На 10 waveIndex 5, Resolve и все доступные клетки слева от X=0 заняты Stone/Gale L3. Состав и скорость волн не менялись.
- Первоначальная попытка пройти выбор в тесте сохранения обратилась к кнопке раньше появления панели. В итоговом тесте переход проходит через меню с чтением ожидающего слота. Неудачные прогоны при отладке не засчитаны. После первичного контроля Архива масштаб кристалла изменён для трёх новых построек. Итоговые кадры получены после этой правки.

В FinalOccupiedFinish используется тот же временный слот шестой волны с 7000 золота. На 9 стоят две Gale L1 на (4,0) и (4,−2), Печать не применяется. На 10 стоят две Gale L1 на (4,0) и (4,2), Печать на тике 120 по ведущей цели. Записывается первый импульс после прорыва и приближение Стража к Сердцу на 0,7 единицы. В обоих разрешениях совпали тики и ОЗ.

## Команды

Запуск из корня одного checkout без второго Editor. Не переключать ветки с посторонними изменениями. Сначала проверить Git и процессы. Примеры используют пустой каталог под новые отчёты. Сценарии с переменными окружения для перезапуска требуют отдельной записи перед чтением.

```bash
D="$PWD/TestResults/MAP3"
R=Docs/review/MAP.REWORK.3
mkdir -p "$D"
cp "$R/tests/run" "$D/run"
```

[Запуск Unity](tests/run) передаёт тип прогона и аргументы в Editor. Для исходного прогона использован e7d5f6cb перед изменением префабов. На этапе подготовки исходные снимки записаны прямо в before. Для повторной проверки указывайте свободный каталог.

```bash
"$D/run" BaseBalance edit -testFilter HybridBalanceTests.BlessingAttribution
cmp Docs/review/HYBRID.3/data/attribution.csv TestResults/HYBRID.3/replay/attribution.csv
cp TestResults/HYBRID.3/replay/attribution.csv "$D/base.csv"
VEILWARD_FINAL="$PWD/$R/before" "$D/run" Base play -testFilter HybridPanelTests.FinalIslands
node ArtSource/FinalIslands/layout.mjs
```

Проверки импорта на каждой стадии, затем итоговые кадры на 5c3f00ec. Финальные тесты дополнительно требуют единственного правильного неба, входа Стража и обгона, поэтому для исходной сцены нужен именно ранний сценарий.

```bash
art='MountainFinish_;DayIsland_CoversWholeFootprintInCameraProjection;DayIsland_MobileTextureBudget'
"$D/run" ArchiveCheck edit -testFilter "$art"
VEILWARD_FINAL="$D/archive" "$D/run" ArchivePlay play -testFilter 'HybridPanelTests.FinalIslands;GalleryAndBuildCellsAlignWithEnvironment'
"$D/run" CrimsonCheck edit -testFilter "$art"
VEILWARD_FINAL="$D/crimson" "$D/run" CrimsonPlay play -testFilter 'HybridPanelTests.FinalIslands;RouteAndBuildCellsAlignWithFortress'
"$D/run" FinalArt edit -testFilter "$art"
VEILWARD_FINAL="$PWD/$R/after" VEILWARD_FINAL_CLIP="$D/clips" "$D/run" After play -testFilter 'HybridPanelTests.FinalIslands;RoadAndBuildCellsAlignWithSanctuary'
bash "$R/tests/clips.sh"
bash "$R/tests/views.sh"
bash "$R/tests/rebuild.sh"
bash "$R/tests/restart.sh"
bash "$R/tests/events-run" Events2
VEILWARD_FINAL_EVENTS="$D/events" "$D/run" Regular play -testFilter 'HybridPanelTests.FinalColdSlotsAndResults'
VEILWARD_FINAL_EVENTS="$D/events" "$D/run" Occupied play -testFilter 'HybridPanelTests.FinalOccupiedFinish'
cp "$D"/events/*.jpg "$R/after/events/"
cp -R "$D"/events/{16x10,20x9} "$R/after/events/"
```

[Пересборка](tests/rebuild.sh) вызывает по очереди RebuildSunkenArchiveMission, RebuildCrimsonGateMission, RebuildLastSealMission и IosBuild.ValidateProject дважды. [Слоты](tests/restart.sh) включают три отдельных запуска Unity. [Специальные эпизоды](tests/events-run) сохранены в after/events, исторические PNG перенесены в after/history через sips -s format jpeg -s formatOptions 93. Для CrimsonBase на время одного запуска использован только исходный P_Environment_CrimsonGate.prefab из 623d3f9d в том же checkout с сохранением и точным восстановлением нового префаба.

```bash
VEILWARD_FINAL_EVENTS="$D/base-events" "$D/run" CrimsonBase play -testFilter HybridPanelTests.FinalCrimsonSealTiming
./Scripts/run-static-checks.sh
"$D/run" EditMode edit
python3 -B Scripts/verify_unity_test_results.py "$D/EditMode.xml"
# Первые два полных прогона сохранены как PlayFirst и PlaySecond на указанных выше версиях.
# Для текущего состояния достаточно последнего запуска PlayMode.
"$D/run" PlayMode play
python3 -B Scripts/verify_unity_test_results.py "$D/PlayMode.xml"
cmp Docs/review/HYBRID.3/data/attribution.csv TestResults/HYBRID.3/replay/attribution.csv
python3 -B "$R/tests/compare.py" "$R" TestResults/HYBRID.3/replay/attribution.csv "$D/base.csv"
python3 -B "$R/tests/archive.py"
git diff --check 623d3f9d HEAD
```

Проверка приложенных материалов без повторного запуска Unity. В XML заменены локальные пути, сжатие gzip без времени записи. Сравнение профиля использует медианы и геометрические границы из снимков. Полный EditMode может пересериализовать общие сцены и материалы. Перед финальной сверкой нужно проверить такие изменения, сохраняя исходные пользовательские правки.

```bash
python3 -B "$R/tests/compare.py"
diff -u "$R/tests/round-1.sha256" "$R/tests/round-2.sha256"
shasum -c "$R/tests/round-2.sha256" -a 256
for f in "$R"/tests/*.xml.gz; do
    gzip -dc "$f" > "$D/verify.xml"
    python3 -B Scripts/verify_unity_test_results.py "$D/verify.xml" || exit 1
done
```
