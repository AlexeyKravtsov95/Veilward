# «Туманные террасы» · приёмка миссии 5

База `3c92970` (merge #172). Unity 6000.3.28f1, iOS в Editor, Game View на Metal, macOS 27.0.1 (26A434), arm64, Apple M4 Pro. [Спецификация MT-01–06](../../MIST_TERRACES.md)

## VERIFIED

### Бой и баланс

Два старта на 280 золота и 14 ОЗ. Первая расстановка использует Ветер у ворот и Камень у Сердца. Вторая размещает Пламя на обоих участках и добавляет Прилив и Пар. Волновые команды выполняются в порядке строк. После третьей волны выбирается Камень или Прилив соответственно. Все башни остаются на L1. В обоих прохождениях Печать Разрыва не применяется.

| Волна | Ветер + Камень | Пламя + Прилив |
| --- | --- | --- |
| 1 | Gale (−5,0), (−4,0), (−2,0) | Flame (−5,0), (−4,0), (3,0), (4,0) |
| 2 | Gale (4,0) | Flame (−2,0) |
| 3 | Gale (−2,2) | Flame (−2,2) |
| 4 | Stone (3,0), (4,1) | Tide (−3,−2), Steam (4,1) |
| 5 | Stone (6,0), Gale (3,−2) | Steam (4,3) |
| 6 | Stone (4,3), Gale (−3,−2) | Steam (6,0), Tide (2,−2) |

| Волна | Враги | Утечки, Ветер / Пламя | ОЗ, Ветер / Пламя | Золото после волны, Ветер / Пламя |
| --- | ---: | --- | --- | --- |
| 1 | 5 | 0 / 0 | 14 / 14 | 137 / 97 |
| 2 | 7 | 0 / 0 | 14 / 14 | 172 / 142 |
| 3 | 9 | 0 / 0 | 14 / 14 | 225 / 205 |
| 4 | 12 | 0 / 0 | 14 / 14 | 205 / 195 |
| 5 | 16 | 0 / 0 | 14 / 14 | 231 / 281 |
| 6 | 20 | 0 / 0 | 14 / 14 | 293 / 343 |

Обе расстановки получили по три звезды. Контроль шестой волны стартует из сохранения Ветер + Камень. Башни у Сердца продаются, золото вкладывается в улучшение башен у ворот, Печать не применяется. Оборона у ворот убивает 9 врагов и терпит поражение с 0 ОЗ. Распределённая оборона убивает всех 20 за 846 тиков. [Результаты по волнам и контроль](runs.txt) · [Чекпойнт Ветра](intercept-wave-six.json) · [Чекпойнт Пламени](steam-wave-six.json)

### Карта кампании

| Состояние | 20:9 EN | 20:9 RU | 16:10 EN | 16:10 RU |
| --- | --- | --- | --- | --- |
| До, #172 | [кадр](frames/before-20x9-en.webp) | [кадр](frames/before-20x9-ru.webp) | [кадр](frames/before-16x10-en.webp) | [кадр](frames/before-16x10-ru.webp) |
| После, тот же профиль | [кадр](frames/matched-20x9-en.webp) | [кадр](frames/matched-20x9-ru.webp) | [кадр](frames/matched-16x10-en.webp) | [кадр](frames/matched-16x10-ru.webp) |
| После, чистый профиль | [кадр](frames/locked-20x9-en.webp) | [кадр](frames/locked-20x9-ru.webp) | [кадр](frames/locked-16x10-en.webp) | [кадр](frames/locked-16x10-ru.webp) |
| После, все пять пройдены | [кадр](frames/completed-20x9-en.webp) | [кадр](frames/completed-20x9-ru.webp) | [кадр](frames/completed-16x10-en.webp) | [кадр](frames/completed-16x10-ru.webp) |

На парных кадрах выбран Сад ветров, у Святилища три звезды, у Обсерватории две. Лучший исторический результат Обсерватории добавляет ещё одну звезду к общему зачёту. В отдельном профиле с четырьмя сохранёнными победами пятый узел открывается из файла рекорда Сада ветров. Проверены ширина локализованных подписей и счётчиков, зоны нажатия с тестовыми вставками safe area, замки и звёзды. На 20:9 и 16:10 кадры сняты при 1600×720 и 1600×1000.

### Окружение в Play Mode

| Проверка | Кадры штатной камеры |
| --- | --- |
| Подготовка и площадки | [Подготовка](frames/battle-preparation.webp) · [Контекстные площадки](frames/battle-contextual-cells.webp) |
| Волна 3 | [Подсказка EN](frames/battle-flyer-hint-en.webp) · [Подсказка RU](frames/battle-flyer-hint-ru.webp) · [Летун у ворот](frames/battle-flyer-at-gate.webp) |
| Волна 5 | [Летуны и бронированные Тени](frames/battle-mixed-wave.webp) |
| Стыки | [Ворота и дорога](frames/battle-gate-joint.webp) · [Кромка травы](frames/battle-grass-edge.webp) |
| Победы | [Ветер + Камень](frames/battle-intercept-victory.webp) · [Пламя + Прилив](frames/battle-steam-victory.webp) |

`Rebuild Mist Terraces Mission` строит кладку из точек `MistTerraces.asset` и привязывает префаб к `Battle.unity`. Ландшафт, растения, водопады, ворота и Сердце взяты из набора проекта. Выход Летуна использует силуэт и взмахи из #169. Меш тракта генерируется в Unity. Проверены импорт, ссылки, совпадение центра дороги с игровым маршрутом и 14 площадок на поверхности. Крупные планы вырезаны из кадров штатной камеры. [Источники ассетов](../../../ArtSource/InkAndLanterns/Battlefield/PROVENANCE.md) · [Контроль окружения #172](https://github.com/AlexeyKravtsov95/Veilward/pull/172) · [Правила Летуна #169](../../BRIDGE_FLYER_AB.md)

### Кампания и восстановление

- Победа в Саду ветров открывает кнопку «Следующая миссия». Её нажатие начинает первую волну `mist-terraces-v1`. При сохранении победы только в резервном слоте меню восстанавливает рекорд и сохраняет приоритет основного боевого слота.
- Старт из карты и Retry после победы начинают с первой волны. Максимум кампании 15, первая иллюстрация открывается за 6. Повтор той же оценки учитывает один рекорд.
- Отдельный процесс Unity открывает сохранённый профиль из Bootstrap. Continue восстанавливает `mist-terraces-v1`, волну 2, три башни, 14 ОЗ и 137 золота без изменения байтов чекпойнта.

### Static

38/38 тестов валидатора прошли. Проверены версия Unity, пакеты, пары `.meta`, GUID и Assembly Definitions. `git diff --check` прошёл. Unity проверил ссылки сохранённых сцен и префабов командой `IosBuild.ValidateProject`. Повторная сборка дала те же байты меша, префаба, Battle и новых `.meta`. [Static](reports/Static.txt) · [Сравнение после пересборки](reports/Roundtrip.txt) · [Контрольные суммы](rebuild.sha256)

### EditMode

1495/1495, 0 ошибок, пропусков и неопределённых результатов. Тесты сверяют наборы волн Моста, общие характеристики Летуна, попадания всех башен и зачёт звёзд. [EditMode](reports/EditMode.xml.gz)

### PlayMode

221/221, 0 ошибок, пропусков и неопределённых результатов. В отдельном сценарии проверены кнопка «Следующая миссия» и переход. Запись слота и Continue прошли по 1/1 в двух отдельных процессах Unity. [PlayMode](reports/PlayMode.xml.gz) · [Запись](reports/Write.xml.gz) · [Continue](reports/Restart.xml.gz)

### Команды

Для исходного кадра на `3c92970` выполнен `CampaignMapPlayModeTests.WindGardenMap_ReleasedObservatoryRecordUnlocksFourthNode` с `VEILWARD_WIND_GARDEN_CAPTURE_DIR=$results/before`. [Отчёт исходного прогона](reports/Before.xml.gz)

```bash
unity_app=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app
editor="$unity_app/Contents/MacOS/Unity"
results="$PWD/TestResults/mist-terraces"
mkdir -p "$results"

"$editor" -batchmode -quit -projectPath "$PWD" -buildTarget iOS \
  -executeMethod Veilward.Editor.BattleSceneBuilder.RebuildMistTerracesMission -logFile "$results/RebuildRoundtrip.log"
"$editor" -batchmode -quit -projectPath "$PWD" -buildTarget iOS \
  -executeMethod Veilward.Editor.BattleSceneBuilder.RebuildCampaignMenu -logFile "$results/RebuildMenu.log"
"$editor" -batchmode -nographics -quit -projectPath "$PWD" -buildTarget iOS \
  -executeMethod Veilward.Editor.IosBuild.ValidateProject -logFile "$results/ValidateFinal.log"
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
"$editor" -batchmode -nographics -projectPath "$PWD" -buildTarget iOS \
  -runTests -testPlatform EditMode -testResults "$results/EditMode.xml" -logFile "$results/EditMode.log"
python3 Scripts/verify_unity_test_results.py "$results/EditMode.xml"

run_play() {
  local name="$1"
  local profile="$2"
  shift 2
  caffeinate -dis open -W -a "$unity_app" \
    --env "VEILWARD_MIST_TERRACES_CAPTURE_DIR=$results/battle" \
    --env "VEILWARD_MIST_MAP_CAPTURE_DIR=$results/after" \
    --env "VEILWARD_WIND_GARDEN_CAPTURE_DIR=$results/matched" \
    --env "VEILWARD_MIST_TERRACES_RESTART_ROOT=$profile" \
    --args -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation -runTests -testPlatform PlayMode \
    -testResults "$results/$name.xml" -logFile "$results/$name.log" -screen-width 1600 -screen-height 900 "$@"
  python3 Scripts/verify_unity_test_results.py "$results/$name.xml"
}

mist_profile="$(mktemp -d "$results/restart.XXXXXX")"
run_play Write "$mist_profile" -testFilter MistTerracesMissionPlayModeTests.MistTerracesRestart_WriteWaveTwo
run_play Restart "$mist_profile" -testFilter MistTerracesMissionPlayModeTests.MistTerracesRestart_ContinueReadsTheExactCheckpoint
run_play PlayModeVerified ""
git diff --check origin/main
```

Пересборка меню назначает Unity fileID заново. Сохранены существующие ID и ссылки сцены, перенесены только позиции узлов, запись миссии и размеры шрифта счётчиков. После EditMode восстановлена посторонняя сериализация от штатного теста пересборки. Play Mode пройден с итоговыми ссылками и конфигурацией. PNG перекодированы в WebP командой `cwebp -q 88 -m 6`.

### Сохранение раскладки при пересборке

Тест временно сдвигает Сад ветров с `(0.550, 0.697)` на `(0.563, 0.678)` в `MainMenu.unity`. Каждый сценарий отдельно запускает штатную команду и сравнивает координаты всех пяти узлов после повторного открытия сцены. Тест восстанавливает байты MainMenu и Battle. Кадры выше относятся к той же сохранённой раскладке.

| Команда | До правки | После правки |
| --- | --- | --- |
| `VEILWARD/Rebuild Campaign Menu` | `(0.550, 0.697)` | `(0.563, 0.678)` |
| `VEILWARD/Rebuild Player UI` | `(0.550, 0.697)` | `(0.563, 0.678)` |

Оба сценария воспроизвели сброс до правки и прошли после неё. [Ожидаемые падения](reports/layout-rebuild/BeforeFix.xml.gz) · [Результаты после правки](reports/layout-rebuild/AfterFix.xml.gz)

Повторные полные проверки правки прошли. Static 38/38, EditMode 1497/1497 и PlayMode 221/221, без пропусков. `git diff --check` прошёл, Git blob `MainMenu.unity` совпал с `68f9259`. [Static](reports/layout-rebuild/Static.txt) · [EditMode](reports/layout-rebuild/EditMode.xml.gz) · [PlayMode](reports/layout-rebuild/PlayMode.xml.gz)

В окружении выше целевой прогон выполняется так.

```bash
layout_results="$results/rebuild-layout"
mkdir -p "$layout_results"
"$editor" -batchmode -nographics -projectPath "$PWD" -buildTarget iOS \
  -runTests -testPlatform EditMode -testFilter BattleSceneBuilderTests.Rebuild_PreservesAuthoredCampaignLayout \
  -testResults "$layout_results/AfterFix.xml" -logFile "$layout_results/AfterFix.log"
python3 Scripts/verify_unity_test_results.py "$layout_results/AfterFix.xml"
```

## NOT VERIFIED / BLOCKED

Финальное дизайн-ревью и проверки на физических устройствах входят в общую prerelease QA. [#53](https://github.com/AlexeyKravtsov95/Veilward/issues/53) · [#54](https://github.com/AlexeyKravtsov95/Veilward/issues/54) · [#55](https://github.com/AlexeyKravtsov95/Veilward/issues/55)
