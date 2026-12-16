# Как повторить BALANCE.1

Запуск из корня существующего checkout с закрытым Editor. macOS 27.0.1 arm64, M4 Pro, Metal, Unity 6000.3.28f1 (8f082d2fe476), iOS target, Burst compilation выключена. Штатный [runner](../../MAP.REWORK.3/tests/run) вызывает Unity с `-projectPath "$PWD" -buildTarget iOS --burst-disable-compilation`. Для edit добавляет `-batchmode -nographics`, для play запускает графический редактор. Команды выполняются последовательно. Рабочие файлы прогона перезаписываются в TestResults/Bal91.

## Проверка без запуска Unity

```sh
d=TestResults/Bal91
out=Docs/review/BALANCE.1/campaign
python3 "$out/report.py"
```

[Скрипт](report.py) заново собирает metrics.csv, factors.csv и data/summary.csv.gz. Проверяет контрольные поля и SHA-256 исходного CSV, старый и новый каталоги цен, выбор варианта по каждой карте, журналы MAP.FIX.1 и перенос 600 тиков восстановления после каждого применения. Python 3.12 без дополнительных библиотек. Для чтения CSV и XML достаточно `gzip -dc`.

## Снятие базы

На 56991d2e до правок игровых выпусков использовался тест выгрузки ExportCampaignPacing. Сохранены [62 волны](base-schedule.csv) и [цены](base-prices.csv). Обе серии на стартовых ID совпали побайтно с распакованными файлами MAP.FIX.1. При повторении с готовой ветки выполнить раздел подбора ниже. В нём base-run запрашивает эти же ID явно, а ExportCampaignPacing выгружает уже свежий выпуск.

```sh
mkdir -p "$d/base"
cp Docs/review/MAP.REWORK.3/tests/run "$d/run"
chmod +x "$d/run"
VEILWARD_REPLAY="$d/base" "$d/run" Base edit -testFilter 'ExportCampaignPacing;CampaignGridRanking;BlessingHoldout;CampaignGridRoundTrip'
cp "$d/schedule.csv" "$d/prices.csv" "$d/base/"
gzip -dc Docs/review/MAP.FIX.1/grid-ranking.csv.gz | cmp - "$d/base/grid-ranking.csv"
gzip -dc Docs/review/MAP.FIX.1/holdout.csv.gz | cmp - "$d/base/holdout.csv"
```

## Подбор и решающий прогон

[Планы зафиксированы до подбора](spec.md). Методика ранжирования и докупки приведена в [HYBRID.3](../../HYBRID.3/BALANCE.md). В grid клетка p0…3 переносится в начало рейтинга, выбор проходит все три варианта, 11 очередей. В hold другие 8 очередей, три расстановки, выбор по номеру плана modulo 3, режимы Печати 0, 90, 210. Две новые очереди отложены до CampaignDecisions. Во всех сериях заработок, покупки, цели и урон определяет симуляция. Изначально использованы CreateSessionSimulation и текущие ID. Для пробных групп меняются только данные волн, доход, момент выбора и указанные в таблицах ОЗ.

```sh
mkdir -p "$d"
cp Docs/review/MAP.REWORK.3/tests/run "$d/run"
chmod +x "$d/run"
python3 "$out/report.py" --prepare
VEILWARD_PACING=base-run,trial "$d/run" Trial edit -testFilter MeasurePacing
VEILWARD_PACING=money,dense,both "$d/run" Factors edit -testFilter MeasurePacing
VEILWARD_PACING=tempo,health "$d/run" Tempo edit -testFilter MeasurePacing
VEILWARD_PACING=rev,alt "$d/run" Rev edit -testFilter MeasurePacing
VEILWARD_PACING=refine,steady "$d/run" Refine edit -testFilter MeasurePacing
VEILWARD_PACING=late,mixed "$d/run" Late edit -testFilter MeasurePacing
VEILWARD_PACING=escort,convoy,split "$d/run" Seal edit -testFilter MeasurePacing
VEILWARD_PACING=tail,tail2,tail3,tail4 "$d/run" Tail edit -testFilter MeasurePacing
VEILWARD_PACING=armor,armor2,pincer "$d/run" Armor edit -testFilter MeasurePacing
VEILWARD_REPLAY="$d/replays" "$d/run" Candidate edit -testFilter 'ExportCampaignPacing;MeasurePacing;CampaignDecisions;BlessingAllReleasesRejectCrossedOffersAndStaleCommands;CampaignGridRoundTrip'
python3 "$out/report.py" --compare
```

[База](data/base-run.csv.gz) содержит 8 184 строки grid и 4 214 hold. Для сравнения расширенного журнала исключены single, метка серии и новые колонки диагностики. [Проба](data/trial.csv.gz), [итог](data/final.csv.gz), [остальные опыты](data/) и [решения](data/decisions.csv.gz) используют один формат. Файл trial.csv.gz рядом с README содержит вход владельца. Одноимённый файл в data содержит результаты симуляции.

`commands` показывает фактические команды. `startGold`, `remaining`, `endGold` относятся к началу подготовки, моменту после покупок и концу волны до выбора. `casts` и `targets` идут попарно. Цель — лидер на пути с локального тика соответствующего режима, повтор по готовности. Время в журнале абсолютное. `cooldownIn/Out` показывает остаток восстановления. В `leaks` тип врага, тик и оставшиеся ОЗ. В сводке `buy/upgrade/evolution` — первая волна фактической команды, в агрегате медиана среди выполнивших её. Пустое значение означает отсутствие команды. `skipped` считает подготовки без команд, `idle` выделяет из них недоступность покупки. `peak` измеряется на границе шагов. Первую утечку считаем один раз на бой.

## Сохранения, кадры и полные проверки

```sh
VEILWARD_PACING_COLD=write "$d/run" Write edit -testFilter 'CampaignPacingSlots;CampaignPacingContracts'
VEILWARD_PACING_COLD=read "$d/run" Read edit -testFilter CampaignPacingSlots
VEILWARD_PACING_COLD=read VEILWARD_PACING_FRAMES="$PWD/$d/screens" "$d/run" Menu play -testFilter CampaignPacingTouch
"$d/run" Transitions play -testFilter RealCampaignVictoriesRetryAndNext
VEILWARD_REPLAY="$d/replays" "$d/run" EditMode edit
python3 Scripts/verify_unity_test_results.py "$d/EditMode.xml"
# После выхода редактора проверить изменения от тестовой пересборки.
git diff --stat
"$d/run" PlayMode play
python3 Scripts/verify_unity_test_results.py "$d/PlayMode.xml"
./Scripts/run-static-checks.sh >"$d/static.txt" 2>&1
python3 "$out/report.py" --compare
git diff --check
git diff --cached --check
git diff --check 56991d2e
```

До исправлений полный EditMode дал 1721/1725 из-за старой версии v8 в экспортёрах. PlayMode дал 338/339 из-за потери трёх ОЗ на седьмой волне старым планом без гибрида. В тесте перехода выбран Дальний взгляд для этого плана, требование полного здоровья сохранено. Повторный запуск полных наборов выполнен после исправлений. В графическом прогоне подготовка и выбор используют SyntheticTouchscreen, время боя движется через AdvanceFrame, каждый шаг передаёт 1/30 с. Кадры дают проверку интерфейса и ввода, время симуляции не измеряет FPS.

[pack.py](pack.py) использован для сборки доказательств после всех этапов, включая сохранённую базу. Требуются cwebp и [полные отчёты](tests/). Он маскирует имена домашних каталогов в XML. Для независимой сверки достаточно report.py --compare без перепаковки.
