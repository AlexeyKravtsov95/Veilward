# «Грозовой перевал» · приёмка миссии 7

База `3c1b0e2` (merge #174). Unity 6000.3.28f1, iOS в Editor, Game View на Metal, macOS 27.0.1 (26A434), Apple M4 Pro, arm64. [Спецификация SP-01–04](../../STORM_PASS.md)

## VERIFIED

### Бой и баланс

В каждом забеге Сердце начинает с 16 ОЗ, стартовый запас — 225 золота, бонус за завершение волны — 68. Покупки и улучшения выполняются слева направо в подготовке. Стихию Камня обе расстановки открывают после волны 3. Оба забега закончили на три звезды с 16 ОЗ и нулём применений Печати Разрыва.

| Волна | Пламя и центральное улучшение | Ветер и перехват |
| --- | --- | --- |
| 1 | Пламя (−1,0) и (−5,0) | Ветер (−5,0) и (−2,0) |
| 2 | Пламя (−1,0) → L2 | Ветер (−1,0) |
| 3 | Пламя (4,−1) | Ветер (4,−1) |
| 4 | Камень (−2,0) и (1,−1) | Камень (1,0) и (2,−1) |
| 5 | Пламя (−1,0) → L3 | Камень (1,0) → L2 |
| 6 | Пламя (5,1) | Ветер (−2,0) → L2 |

| Волна | Состав | Окончание, такты Пламя / Ветер | Золото после волны, Пламя / Ветер |
| --- | --- | --- | --- |
| 1 | 5 Теней | 603 / 384 | 198 / 178 |
| 2 | 7 Теней | 629 / 386 | 224 / 229 |
| 3 | 8 Теней | 645 / 428 | 294 / 289 |
| 4 | 5 Теней, 2 бронированные Тени, 2 Летуна | 538 / 533 | 263 / 258 |
| 5 | 6 Теней, 5 бронированных Теней, 4 Летуна | 757 / 763 | 326 / 326 |
| 6 | 6 Теней, 6 бронированных Теней, 6 Летунов | 825 / 697 | 486 / 436 |

Центральный Фонарь на L2 держит в радиусе 11 из 18 единиц пути. В контроле сохранены те же команды и расстановка, оба улучшения этой башни пропущены. Первый прорыв случился на 559-м такте второй волны, после неё осталось 12 ОЗ. Контроль завершился поражением на 943-м такте волны 6. Печать Разрыва в контроле также не применялась. Отдельная башня у правого поворота перехватывает Летунов на подходе к Сердцу. [Волновой журнал](runs.txt) · [Чекпойнт Пламени](central-upgrade-wave-six.json) · [Чекпойнт Ветра](heart-intercept-wave-six.json)

### Карта кампании

| Страница | 20:9 EN | 20:9 RU | 16:10 EN | 16:10 RU |
| --- | --- | --- | --- | --- |
| 1 до, #174 с 18 звёздами | [кадр](../MOONLIT-RUINS/frames/completed-20x9-en.webp) | [кадр](../MOONLIT-RUINS/frames/completed-20x9-ru.webp) | [кадр](../MOONLIT-RUINS/frames/completed-16x10-en.webp) | [кадр](../MOONLIT-RUINS/frames/completed-16x10-ru.webp) |
| 1 после, те же 18 звёзд | [кадр](frames/20x9-en-page-1.webp) | [кадр](frames/20x9-ru-page-1.webp) | [кадр](frames/16x10-en-page-1.webp) | [кадр](frames/16x10-ru-page-1.webp) |
| 2, открыт перевал | [кадр](frames/20x9-en-page-2.webp) | [кадр](frames/20x9-ru-page-2.webp) | [кадр](frames/16x10-en-page-2.webp) | [кадр](frames/16x10-ru-page-2.webp) |

На странице 1 остаются авторские позиции шести миссий. На странице 2 отображается узел 7. Проверены переходы реальным нажатием по UI, выбор, закрытие иллюстрации с возвратом к узлу 7 и сохранение выбранного узла 6 при возвращении. При проверке safe area кнопки и узлы оставались внутри тестового inset, минимальная зона нажатия — 44 логические единицы. В 1600×720 и 1600×1000 подписи и звёзды помещаются, название перевала не пересекается с управлением страницами. Обе команды пересборки сохраняют авторские координаты, включая смещённый в тесте узел 7.

### Прогресс и сейвы

Свежая победа в Лунных руинах даёт перейти на первую волну перевала через «Следующая миссия». Ранее записанный рекорд открывает запуск с карты. При удалённом рекорде и валидной старой победе в резервном слоте меню восстанавливает рекорд и открывает узел 7. Retry возвращает к пустой подготовке волны 1. Continue после завершения процесса читает точный `storm-pass-v1`, восстанавливает весь DTO подготовки волны 6 и приводит к победе на три звезды. Слот до запуска боя совпадает побайтно. Максимум кампании 21 звезда, первая иллюстрация открывается за 6. [Запись](reports/Write.xml.gz) · [Новый процесс](reports/Restart.xml.gz)

### Окружение в Play Mode

| Проверка | Кадры штатной камеры |
| --- | --- |
| Подготовка | [Размещение на центральной площадке](frames/battle-preparation.webp) |
| Улучшение | [Центральный Фонарь L2 и его радиус](frames/battle-central-upgrade.webp) |
| Финальная волна | [Одновременно бронированные Тени и Летуны](frames/battle-mixed-wave.webp) |
| Стыки | [Ворота и дорога](frames/battle-gate-joint.webp) · [Дорога и Сердце](frames/battle-heart-joint.webp) |
| Победы | [Пламя и Камень](frames/battle-central-upgrade-victory.webp) · [Ветер и Камень](frames/battle-heart-intercept-victory.webp) |

Новая геометрия скального острова и дороги создаётся процедурно на основе маршрута `StormPass.asset`. Кладка, скальные текстуры, ворота, Сердце и декор используют штатные ассеты проекта из концептов A/B. Небо и материалы перевала используют их варианты с цветокоррекцией. Источник новых процедурных элементов — этот PR VEILWARD от 10.12.2026. Команда `VEILWARD → Rebuild Storm Pass Mission` собирает префаб и подключает его к сцене боя. Проверены ссылки импорта, геометрия дороги по маршруту и отсутствие её покрытия под всеми восемью площадками. [Происхождение базовых ассетов](../../../ArtSource/InkAndLanterns/Battlefield/PROVENANCE.md) · [Хеши пересборки](rebuild.sha256)

### Quality Gates

- Static 38/38. Версия Unity, пакеты, `.meta`, GUID и сборки прошли валидатор. [Static](reports/Static.txt)
- Полный EditMode 1497/1497, включая REG214 и обе команды пересборки. Дополнительный прогон интерфейса и локализации 34/34. [EditMode](reports/EditMode.xml.gz) · [Интерфейс](reports/UiEditMode.xml.gz)
- Полный графический PlayMode 232/232 за 124 секунды. Целевой прогон кампании и двух миссий 18/18. Запись и новый процесс Continue прошли 1/1 каждый. Во всех отчётах ноль падений, пропусков и неопределённых результатов. [PlayMode](reports/PlayMode.xml.gz) · [Целевой PlayMode](reports/Focused.xml.gz)
- `IosBuild.ValidateProject` прошёл проверку состава сцен и ссылок. `git diff --check` прошёл.

### Воспроизведение

```bash
results="$PWD/TestResults/StormPass"
mkdir -p "$results"

unity run . --log-file "$results/Rebuild.log" --no-tail -- \
  -nographics -buildTarget iOS -executeMethod Veilward.Editor.BattleSceneBuilder.RebuildStormPassMission
unity run . --log-file "$results/Validate.log" --no-tail -- \
  -nographics -buildTarget iOS -executeMethod Veilward.Editor.IosBuild.ValidateProject
unity test . --mode EditMode --output "$results/EditMode.xml" -- \
  -nographics -buildTarget iOS -logFile "$results/EditMode.log"
python3 Scripts/verify_unity_test_results.py "$results/EditMode.xml"

run_play() {
  local name="$1" restart_root="$2"
  shift 2
  caffeinate -disu open -W -a "/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app" \
    --env "VEILWARD_STORM_CAPTURE_DIR=$results/battle" \
    --env "VEILWARD_STORM_MAP_CAPTURE_DIR=$results/map" \
    --env "VEILWARD_STORM_RESTART_ROOT=$restart_root" \
    --args -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation -runTests -testPlatform PlayMode \
    -testResults "$results/$name.xml" -logFile "$results/$name.log" -screen-width 1600 -screen-height 900 "$@"
  python3 Scripts/verify_unity_test_results.py "$results/$name.xml"
}

profile="$(mktemp -d "$results/restart.XXXXXX")"
run_play Focused "" -testFilter 'StormPassMissionPlayModeTests|CampaignMapPlayModeTests|MoonlitRuinsMissionPlayModeTests'
run_play Write "$profile" -testFilter StormPassMissionPlayModeTests.Restart_WritePreparationBeforeFinal
run_play Restart "$profile" -testFilter StormPassMissionPlayModeTests.Restart_ContinuesExactPreparationAndFinishes
run_play PlayMode ""
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
git diff --check origin/main
```

Бой воспроизводится со штатными командами контроллера и фиксированным тестовым тактом 30 Гц. Кадры сняты из Game View, стыки вырезаны из кадров штатной камеры. PNG перекодированы в WebP командой `cwebp -q 88 -m 6`. Unity при импорте сериализует отдельные свойства материалов повторно. После удаления концевых пробелов при пересборке совпал 21 файл, включая геометрию, конфигурацию, префаб и обе сцены. В трёх материалах URP заново округлил служебный цвет `_Color` менее чем на 0,0000001. Соответствующие `_BaseColor` и остальные поля совпали. Байты посторонних ассетов после автоматического обновления восстановлены. [Сравнение пересборки](roundtrip.txt)

## NOT VERIFIED / BLOCKED

Финальное дизайн-ревью и измерения на физическом iPhone относятся к prerelease QA #53/#54/#55. Отдельный утверждённый художественный референс для перевала не представлен. Кадры проверены по описанию миссии и визуальному стилю штатных ассетов концептов A/B.
