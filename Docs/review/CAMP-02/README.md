# CAMP-02 · Проверка звёзд и рекордов

База `d79cea499` после #163. Unity `6000.3.28f1`, macOS `27.0.1` (`26A434`), Apple Silicon. Оконные прогоны использовали штатные сцены, камеры и свет. Боевые прогоны использовали обычные команды игры и фиксированные тики. [Спецификация](../../CAMP_02.md)

## VERIFIED

### Пороги на существующих прохождениях

| Миссия и маршрут | Версия правил | ОЗ в конце / на старте | Звёзды |
| --- | --- | ---: | ---: |
| Святилище · FLAME experienced | `eight-wave-ability-boss-v4` | 20/20 | 3 |
| Мост между островами · GALE + STONE | `bridge-between-islands-v3` | 7/12 | 2 |
| Мост между островами · FLAME + TIDE | `bridge-between-islands-v3` | 5/12 | 1 |
| Обсерватория · terrace | `observatory-v2` | 14/14 | 3 |

У Моста порог двух звёзд составляет 6 ОЗ. Два победных маршрута дают результаты по обе стороны порога. EditMode покрывает точную половину, один ОЗ ниже неё и нечётное стартовое значение. Запись прогресса проверена отдельно от записи боевого слота, в том числе при отказе файловой системы и последующей попытке.

### Play Mode · EN/RU

| Экран | 20:9 · 1600×720 | 16:10 · 1600×1000 | 4:3 · 1280×960 |
| --- | --- | --- | --- |
| Кампания | [EN](frames/20x9-en-campaign.webp) · [RU](frames/20x9-ru-campaign.webp) | [EN](frames/16x10-en-campaign.webp) · [RU](frames/16x10-ru-campaign.webp) | [EN](frames/4x3-en-campaign.webp) · [RU](frames/4x3-ru-campaign.webp) |
| Победа на Мосту | [EN](frames/20x9-en-victory.webp) · [RU](frames/20x9-ru-victory.webp) | [EN](frames/16x10-en-victory.webp) · [RU](frames/16x10-ru-victory.webp) | [EN](frames/4x3-en-victory.webp) · [RU](frames/4x3-ru-victory.webp) |

Сопоставимые кадры EN размером 1637×913 сняты на тех же маршрутах до и после изменения.

| Экран | До | После |
| --- | --- | --- |
| Победа в Святилище | [Кадр](before/02-sanctuary-victory.webp) | [Кадр](after/02-sanctuary-victory.webp) |
| Победа на Мосту | [Кадр](before/03-bridge-victory.webp) | [Кадр](after/03-bridge-victory.webp) |
| Победа в Обсерватории | [Кадр](before/04-observatory-victory.webp) | [Кадр](after/04-observatory-victory.webp) |
| Меню по завершении кампании | [Кадр](before/05-campaign-complete-menu.webp) | [Кадр](after/05-campaign-complete-menu.webp) |

### Static

38/38 тестов скриптов. Проверены версия Unity, пакеты, `.meta`, GUID и Assembly Definitions. [Отчёт](reports/Static.txt)

### EditMode

1481/1481. Ошибок, пропусков и неопределённых результатов нет. [XML](reports/EditMode.xml.gz)

### PlayMode

192/192. Ошибок, пропусков и неопределённых результатов нет. Полный прогон включает все три миссии и подготовку третьей волны Обсерватории через Continue. [XML](reports/PlayMode.xml.gz)

Целевое прохождение на RU прошло 1/1. Язык выбран до загрузки кампании, поэтому боевые уведомления на кадрах победы используют тот же язык. Сопоставимый базовый прогон прошёл 1/1. [RU XML](reports/Capture-RU.xml.gz) · [Базовый XML](reports/Baseline-PlayMode.xml.gz)

Первый отдельный процесс Unity заработал на Мосту одну звезду, через Retry улучшил рекорд до двух, повторил победу на одну звезду и проиграл. После очистки боевого слота в каталоге остались обе отметки доступа и рекорд версии `bridge-between-islands-v3`. Второй процесс запустил `Bootstrap` с тем же каталогом и показал на карточке Моста две звезды при недоступном Continue. Оба целевых прогона прошли по 1/1. [Заработанный результат XML](reports/Earn.xml.gz) · [Перезапуск XML](reports/Restart.xml.gz)

### Команды

```bash
report="$PWD/TestResults/CAMP-02"
mkdir -p "$report"
editor=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
fixture=Veilward.Tests.PlayMode.BridgeMissionPlayModeTests
run_play() {
  local name="$1"
  shift
  caffeinate -dis "$editor" -projectPath "$PWD" -buildTarget iOS -runTests -testPlatform PlayMode "$@" \
    -testResults "$report/$name.xml" -logFile "$report/$name.log" -screen-width 1600 -screen-height 900
  python3 Scripts/verify_unity_test_results.py "$report/$name.xml"
}
VEILWARD_CAMP02_CAPTURE_LANGUAGE=ru VEILWARD_CAMP02_CAPTURE_DIR="$report/steady-ru" \
  run_play Capture-RU -testFilter "$fixture.Campaign_NewGameToObservatoryVictory"
VEILWARD_CAMP02_CAPTURE_DIR="$report/steady-en" VEILWARD_FULL_CAMPAIGN_CAPTURE_DIR="$report/steady-after" \
  run_play PlayMode-final
profile="$(mktemp -d "$report/restart.XXXXXX")"
VEILWARD_CAMP02_RESTART_ROOT="$profile" run_play Earn -testFilter "$fixture.CampaignRating_RetryImprovesBest_AndWorseRunsPreserveIt"
VEILWARD_CAMP02_RESTART_ROOT="$profile" run_play Restart -testFilter "$fixture.CampaignRating_BootstrapReadsBestFromDisk"
"$editor" -batchmode -nographics -projectPath "$PWD" -buildTarget iOS -runTests -testPlatform EditMode \
  -testResults "$report/EditMode-final.xml" -logFile "$report/EditMode-final.log"
python3 Scripts/verify_unity_test_results.py "$report/EditMode-final.xml"
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
git diff --check origin/main
```

Для сравнения исходного интерфейса тот же тест `Campaign_NewGameToObservatoryVictory` запущен на базе после #163 с `VEILWARD_FULL_CAMPAIGN_CAPTURE_DIR="$report/before"` и без переменных CAMP-02. Размеры файлов матрицы проверены после захвата. PNG перекодированы в WebP без потерь.

## NOT VERIFIED / BLOCKED

Финальное дизайн-ревью и проверки на физических устройствах выполняются отдельно в prerelease QA. [#53](https://github.com/AlexeyKravtsov95/Veilward/issues/53) · [#54](https://github.com/AlexeyKravtsov95/Veilward/issues/54) · [#55](https://github.com/AlexeyKravtsov95/Veilward/issues/55)
