# MAP.REWORK.2 · Воспроизведение

[Пары и видео](README.md) · [Результаты и ограничения](REPORT.md) · [Сценарий](../../../Assets/_Game/Tests/PlayMode/MountainIslandTests.cs) · [Общий ввод, профилирование и захват](../../../Assets/_Game/Tests/PlayMode/DayIslandTests.cs)

## Среда и ревизии

14 декабря 2026 года, macOS 27.0.1, Apple M4 Pro, Metal, Unity 6000.3.28f1, active build target iOS, Burst compilation отключена для тестов. EditMode и пересборка работают в batchmode с nographics. PlayMode графический в обычном Editor. Node 24.15.0, Python 3.12.13, FFmpeg 9.0.2, sips. Один существующий checkout, каждый процесс Unity дожидается выхода предыдущего.

| Этап | Ревизия |
|---|---|
| Исходная игра из origin/main, #197 | `c55fd1fd4ec5cd94060231bdd216a6c48a9f79b2` |
| Спецификация и съёмка базы без правок игры | `71df64cd` |
| Террасы, затем Руины и Перевал | `6f04786d`, `4cc0c6c7`, `b060c82c` |
| Корректировка диска луны и проверка слотов | `9c9dff18` |
| Первая версия на ревью | `4dfe36ce` с материалами в `5f4af11a` |
| После независимого ревью, исправленный настил и кнопки v4 | `f02fc6b39047e90b941af597e32687b75e1a2987` |

## Сценарии

- **Штатный бой.** Отдельные after/5-regular.jpg, 6-regular.jpg, 7-regular.jpg сняты в Battle на тике 200 третьей волны при записи слотов, Game View 1637×913. Для v4 новый старт, покупки Gale и Stone в порядке HYBRID.3, Печать от тика 120 по передней цели при доступности. Использованы обычная экономика и все три волны с начала без выдачи золота. Continue читает сохранения до и после выбора в двух каталогах на карту. Для исторических v1 применены существующие сценарии перезапуска миссий.
- **Сравнение оформления.** Русский MainMenu, тестовый профиль с открытыми узлами до 8. После выбора в меню — штатная подготовка Battle с закрытой первой подсказкой. Снимки 1600×720 и 1600×1000 сделаны через CampaignMenuTestUi.AtGameViewSizes. Снимок preview показывает первую площадку, upgrade — повторный выбор. Для full в тестовом checkpoint задано 7000 золота, включая контрольный Мост. Для hybrids задано 3000 и построены четыре гибрида L3 рядом с финишем.
- **Серия шестой волны.** SetPending переводит тестовую копию в завершение 3/6. Выбор касанием, подтверждение, Continue. Для съёмки задаются waveIndex 5 и баланс 500 на Террасах и Руинах, 515 на Перевале. По порядку установлены Flame, Tide, Gale, Stone. На 7 башня Tide в (1,0) улучшена и преобразована в Storm. На ×1 проверена пауза на тике 180, на 7 применена Печать в точке (−2,1) на тике 210 при обеих скоростях. Отдельно проверена гибель Стража на 6 с составом LongFire и 1200 золота. Точки установки указаны в MountainWave и WardenFall.
- **Кнопки после победы v4.** MountainVictoryButtonsRestartWithCurrentRules проверяет обе кнопки последовательно для каждой карты. SetPending, выбор как в HYBRID.3, подготовка шестой волны с балансом 7000 и полная застройка чередующимися Gale и Stone уровня 2. Волна доигрывается до победы. После каждого нажатия проверяются ID, нулевая волна подготовки, отсутствие башен и бонуса.
- **Последний поворот.** Approach пропускает противников без башен. На 5 выбрана третья волна, на 6 шестая с Gift, на 7 первая. В этих сериях turn и finish снимаются при остатке пути менее 2,15 и 0,55 единицы, leak при первом импульсе урона. На 5 flight снят на тике 105. На 6 overtake соответствует выходу Летуна вперёд. Состав и скорость самих противников нигде не подменялись.
- **Кадры и видео.** В тестовой съёмке время ведёт AdvanceFrame с фиксированным шагом 1/30 с, автоматические часы заморожены. На ×2 выполняются два тика за шаг. Серии wave и fast сверяют номер тика. Видео — восемь секунд шестой волны ×1 без звука, из Game View, каждый третий тик с 123 по 360, 80 JPEG, H.264 1600×720 при 10 кадрах/с. Это покадровая запись, по ней нельзя оценить FPS устройства. Вырезки в views сохраняют масштаб оригинала, пары уменьшены до общей ширины 1920, миниатюры до 640.

## Команды из корня проекта

Исполняемый [run](tests/run) совпадает с MAP.REWORK.1. При повторном запуске используйте отдельное свободное место под результаты и проверьте состояние Git и отсутствие работающего Editor. Для одного маршрута перезапуска тест MountainColdSlots использует TestResults/MAP2/cold. Исходные XML в tests сжаты gzip без меток времени, домашний и временный каталоги обезличены.

```bash
R=Docs/review/MAP.REWORK.2
D="$PWD/TestResults/MAP2"
mkdir -p "$D"
cp "$R/tests/run" "$D/run"
```

Контроль до правок. Команда cmp для HYBRID.3 проверяет весь файл. Base2 выполняется на стадии спецификации с тестом MountainIslands. Эскизы и разметка строятся после переноса исходных снимков в before.

```bash
"$D/run" BaseBalance edit -testFilter HybridBalanceTests.BlessingAttribution
cmp Docs/review/HYBRID.3/data/attribution.csv TestResults/HYBRID.3/replay/attribution.csv
VEILWARD_MOUNTAINS="$D/before" "$D/run" Base2 play -testFilter HybridPanelTests.MountainIslands
node ArtSource/MountainIslands/layout.mjs
```

Первый перенос на Террасы проверен отдельно до работы с двумя другими префабами.

```bash
"$D/run" T1check edit -testFilter 'DayIsland_CoversWholeFootprintInCameraProjection;DayIsland_MobileTextureBudget'
VEILWARD_MOUNTAINS="$D/terraces" "$D/run" T1play play -testFilter 'HybridPanelTests.MountainIslands;RouteAndBothDefenseZonesAreOnTheVisibleTerrain'
```

Финальные проверки на версии игры из PR. [Пересборка](tests/rebuild.sh) вызывает по порядку RebuildMistTerracesMission, RebuildMoonlitRuinsMission, RebuildStormPassMission и IosBuild.ValidateProject дважды. [Перезапуск](tests/restart.sh) выбирает отдельные группы записи и чтения v1 и v4.

```bash
"$D/run" FinalArt edit -testFilter 'MountainFinish_;DayIsland_CoversWholeFootprintInCameraProjection;DayIsland_MobileTextureBudget'
VEILWARD_MOUNTAINS="$D/new" VEILWARD_MOUNTAIN_CLIP="$D/clips" "$D/run" FinalAfter play -testFilter HybridPanelTests.MountainIslands
bash "$R/tests/clips.sh"
bash "$R/tests/rebuild.sh"
bash "$R/tests/restart.sh"
./Scripts/run-static-checks.sh
"$D/run" PlayMode play
"$D/run" EditMode edit
cmp Docs/review/HYBRID.3/data/attribution.csv TestResults/HYBRID.3/replay/attribution.csv
python3 -B "$R/tests/compare.py" "$R" TestResults/HYBRID.3/replay/attribution.csv
git diff --check c55fd1fd HEAD
```

При первичной съёмке базы на 7 ConfirmPreview ставил Печать в очередь на тике 210, а тест успевал выполнить шаги до LateUpdate. В финальном тесте сразу после подтверждения вызывается DispatchIntent с проверкой LastCast. Для сопоставимых кадров на 7 повторно снята база. В том же checkout на время SyncedBase использованы три исходных P_Environment из `71df64cd` и сценарий из `4dfe36ce` с ожиданием отсутствия всех трёх новых небес (`string sky = null`). После выхода Unity восстановлены префабы и тест из `4dfe36ce`, проверены SHA-256. Для миссии 7 в before на обоих размерах из SyncedBase взяты wave216, wave270, wave360, fast270, fast360 и combat. Остальные исходные кадры сняты до работы над оформлением. Сводные медианы совпали с первым прогоном.

```bash
VEILWARD_MOUNTAINS="$D/sync" VEILWARD_MOUNTAIN_CLIP="$D/syncClips" "$D/run" SyncedBase play -testFilter HybridPanelTests.MountainIslands
```

Оригиналы FinalAfter из new сохранены в after. Убраны одинаковые копии меню и подмножества loaded.csv, вошедшие в battlefield.csv. Для ×2 оставлены тики 270 и 360. Три regular.jpg взяты из cold/5-pending, 6-pending и 7-pending. [Скрипт пар](tests/views.sh) готовит производные изображения и SSIM из before и after. Сверка уже приложенных результатов не требует Unity.

```bash
bash "$R/tests/views.sh"
python3 -B "$R/tests/compare.py"
diff -u "$R/tests/round-1.sha256" "$R/tests/round-2.sha256"
shasum -c "$R/tests/round-2.sha256" -a 256
for f in "$R"/tests/*.xml.gz; do
    gzip -dc "$f" > "$D/verify.xml"
    python3 -B Scripts/verify_unity_test_results.py "$D/verify.xml" || exit 1
done
```

### Исправление по итогам ревью

На версии `5f4af11a` с новыми проверками материала из `f02fc6b3` три случая MountainFinish воспроизвели неверную очередь 2455. [Отрицательный контроль](tests/FloorBefore.expected-failure.gz) содержит 0/3 и исключён из списка успешных XML. После пересборки трёх префабов материал настила использует очередь 2985 без записи Z и маски. Оригиналы с дефектом остались в истории PR. При настройке теста победы v4 исправлен выбор доступной для миссии карты благословения. Для победы над бронёй заменена монорасстановка Gale на сочетание с Stone. Экономика игры не менялась.

```bash
"$D/run" FloorBefore edit -testFilter 'MountainFinish_'
# После изменения материала и пересборки трёх окружений
"$D/run" FloorAfter edit -testFilter 'MountainFinish_'
"$D/run" Victory3 play -testFilter 'HybridPanelTests.MountainVictoryButtons'
```

Крупные пары для второго просмотра (нужен локальный коммит первой версии PR) получены из finish.jpg.

```bash
for a in 20x9 16x10; do
    if [ "$a" = 20x9 ]; then crop=410:218:926:194; else crop=430:254:1040:308; fi
    git show "5f4af11a:$R/after/$a/7/finish.jpg" > "$D/first-$a.jpg"
    ffmpeg -y -v error -i "$D/first-$a.jpg" -i "$R/after/$a/7/finish.jpg" \
      -filter_complex "[0:v]crop=${crop}[a];[1:v]crop=${crop}[b];[a][b]hstack" \
      -frames:v 1 -q:v 1 "$R/views/7-review-$a.jpg"
done
```

## VERIFIED

| Проверка | Выполнено успешно |
|---|---|
| [Статика и проект](tests/static.txt) | 38/38, версия, пакеты, .meta, GUID и asmdef |
| [Исходный баланс](tests/BaseBalance.xml.gz) · [Исходная сцена](tests/Base2.xml.gz) · [Печать на базе](tests/SyncedBase.xml.gz) | 1/1 + 1/1 + 1/1 |
| Террасы отдельно, [EditMode](tests/T1check.xml.gz) и [PlayMode](tests/T1play.xml.gz) | 14/14 и 2/2 |
| [Импорт, альфа и финиши](tests/FinalArt.xml.gz) · [Игровые кадры](tests/FinalAfter.xml.gz) | 23/23 и 1/1 |
| [Материал настила](tests/FloorAfter.xml.gz) · [Retry и Next на v4](tests/Victory3.xml.gz) | 3/3 и 1/1 |
| [Записать](tests/Cold-write.xml.gz) и [прочитать в другом процессе](tests/Cold-read.xml.gz) | 4/4 и 4/4 |
| [Полный графический PlayMode](tests/PlayMode.xml.gz) | 321/321, 187,28 с |
| [Полный EditMode](tests/EditMode.xml.gz) | 1685/1685, 106,38 с |

Все XML в таблице прошли verify_unity_test_results.py без failed, inconclusive и skipped. Это отдельные запуски с пересечением сценариев. В ходе отладки для тестового Storm скорректирована сумма с 500 до 515 по фактической цене, для слотов исправлены момент передачи команды Печати и переход к выбору через меню. Эти ранние попытки не засчитаны в итоговые прогоны.

## NOT VERIFIED / BLOCKED

Сборка окружений и валидация проекта выполнены в Editor. Мобильные пакеты не собирались. Аппаратные измерения, финальный арт и права перечислены в [ограничениях](REPORT.md). Статус GitHub Quality Gates и независимое ревью относятся к PR.
