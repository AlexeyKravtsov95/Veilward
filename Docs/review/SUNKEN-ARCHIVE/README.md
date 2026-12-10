# «Затопленный архив» · приёмка миссии 8

База `25a6e60` (merge #175). Unity 6000.3.28f1, iOS в Editor, Game View на Metal, macOS 27.0.1 (26A434), arm64. [Спецификация SA-01–04](../../SUNKEN_ARCHIVE.md)

## VERIFIED

### Бой и баланс

У Сердца 16 ОЗ. Стартовый запас — 205 золота, бонус за волну — 68. Рой v2 имеет 44 ОЗ, скорость 1,82, броню 0, утечку 1 и награду 6. Интервал появления Роя — 7 тактов. Для бронированных Теней Архива использованы 128 ОЗ, броня 5, скорость 0,82, утечка 2 и награда 9. Интервал 80–82 такта оставляет 2,19–2,24 единицы пути между ними на прямой без замедления. У разворота `(1, 0)` встречные участки на расстоянии 2 единиц попадают в радиус штатного перехода Грозы.

В пробном варианте с 140 ОЗ и бронёй 8 четыре башни Ветра L1 пропустили семь из восьми врагов в волне 4. Для итоговой версии взяты параметры Архива выше, а покупка башни Ветра перед третьей волной заменена улучшением центральной башни.

Оба забега прошли с 16 ОЗ, нулём утечек и тремя звёздами. Печать Разрыва не применялась. Прилив открывается после третьей волны. Команды каждой строки выполняются слева направо в подготовке.

| Волна | Пар · Пламя и Прилив | Гроза · Ветер и Прилив |
| --- | --- | --- |
| 1 | Пламя (−3, 0) и (−1, 0) | Ветер (−5, 0) и (0, 0) |
| 2 | Пламя (−3, 0) → L2 | Ветер (−3, −2) |
| 3 | Пламя (4, 1) | Ветер (0, 0) → L2 |
| 4 | Прилив (0, 0), Пар (2, 0) | Прилив (−1, 0), Гроза (2, 0) |
| 5 | Пар (2, 0) → L2 | Ветер (4, −2) |
| 6 | Пламя (4, −2) и (−3, −2) | Гроза (2, 0) → L2 |

| Волна | Состав | Такты Пар / Гроза | Золото Пар до → после | Золото Гроза до → после | ОЗ Пар / Гроза | Утечки Пар / Гроза |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | 5 Теней | 562 / 544 | 65 → 178 | 45 → 158 | 16 / 16 | 0 / 0 |
| 2 | 7 Теней | 558 / 500 | 73 → 204 | 78 → 209 | 16 / 16 | 0 / 0 |
| 3 | 8 Роя | 474 / 266 | 134 → 250 | 89 → 205 | 16 / 16 | 0 / 0 |
| 4 | 8 бронированных Теней | 1002 / 1430 | 80 → 220 | 35 → 175 | 16 / 16 | 0 / 0 |
| 5 | 12 Роя | 300 / 273 | 55 → 195 | 95 → 235 | 16 / 16 | 0 / 0 |
| 6 | 13 бронированных Теней | 1256 / 1619 | 55 → 240 | 70 → 255 | 16 / 16 | 0 / 0 |

«До» — золото после покупок, при старте волны. На такте 105 волны 5 Пар от пары статусов снял по 12 ОЗ у четырёх врагов (ID 31, 32, 33 и 34). На такте 66 волны 5 Гроза от пары статусов сняла по 7 ОЗ у двух дополнительных целей (ID 32 и 33), начав цепь в ID 31. Координаты и фактический урон записаны из боевых событий, которыми питаются эффекты в сцене. [Журнал боя](runs.txt) · [Чекпойнт Пара](steam-wave-six.json) · [Чекпойнт Грозы](storm-wave-six.json)

### Гроза между ветвями центрального разворота

На 217-м такте пятой волны первый переход встроенной Грозы II прошёл с нижней ветви галереи на верхнюю. Рой #32 находился в `(0.049, -1.000)`, Рой #40 — в `(0.554, 1.000)`. Координаты указаны по осям мира X и Z. Длина перехода — 2,063 при радиусе 2,250. Цель #40 потеряла 11 ОЗ. На кадре дуга у разворота соединяет обе группы. [Кадр штатной камеры](frames/battle-storm-cross-bend.webp) · [Событие из журнала](storm-cross-bend.txt) · [Целевой PlayMode](reports/StormBend.xml.gz)

Для воспроизведения пройдите первые четыре волны по таблице Грозы. В подготовке пятой волны продайте все пять башен, постройте Грозового карпа на (−3, 0), улучшите его до II и запустите волну. Кадр снят через два такта после события урона, когда штатный эффект уже дорисовал первый переход. Проверка использует реальные попадания боя и фиксированный шаг 30 Гц. [Регрессия SA-05](../../SUNKEN_ARCHIVE.md)

### Карта кампании

| Страница | 20:9 EN | 20:9 RU | 16:10 EN | 16:10 RU |
| --- | --- | --- | --- | --- |
| 2 до, #175 с открытым Перевалом | [кадр](../STORM-PASS/frames/20x9-en-page-2.webp) | [кадр](../STORM-PASS/frames/20x9-ru-page-2.webp) | [кадр](../STORM-PASS/frames/16x10-en-page-2.webp) | [кадр](../STORM-PASS/frames/16x10-ru-page-2.webp) |
| 2 после, открыт Архив | [кадр](frames/20x9-en-page-2.webp) | [кадр](frames/20x9-ru-page-2.webp) | [кадр](frames/16x10-en-page-2.webp) | [кадр](frames/16x10-ru-page-2.webp) |

На первой странице узлы 1–6, на второй 7–8. Координаты Архива на странице — (0,72, 0,54). В матрице 1600×720 и 1600×1000 подписи умещаются, а плашка Архива отделена от кнопки иллюстрации. Проверены зоны тапа не менее 44 логических единиц, safe area, блокировка узла до победы и возврат из иллюстрации к выбранному узлу. Обе команды пересборки сохраняют авторские координаты, в том числе намеренно изменённые в тесте.

### Кампания и сейвы

Победа на Грозовом перевале запускает Архив через «Следующая миссия». Ранее записанный рекорд открывает запуск с карты. При удалённом рекорде меню импортирует валидную победу из резервного чекпойнта Перевала. Retry возвращает к пустой подготовке первой волны Архива. Новый процесс через Bootstrap → Main Menu → Continue восстанавливает `sunken-archive-v1` и полный DTO подготовки шестой волны. Слот до запуска боя совпадает побайтно. Продолжение завершилось на три звезды. Максимум кампании — 24 звезды, первая иллюстрация открывается за 6. [Запись](reports/Write.xml.gz) · [Новый процесс](reports/Continue.xml.gz)

### Окружение в Play Mode

| Проверка | Кадры штатной камеры |
| --- | --- |
| Подготовка | [Сухая галерея, две башни и затопленные стеллажи](frames/battle-preparation.webp) |
| Плотная волна | [Пар по группе Роя](frames/battle-steam-swarm-reaction.webp) · [Два перехода Грозы](frames/battle-storm-swarm-reaction.webp) |
| Стыки | [Ворота и дорога](frames/battle-gate-joint.webp) · [Дорога и Сердце](frames/battle-heart-joint.webp) · [Трава, скала и вода](frames/battle-grass-cliff.webp) |
| Победы | [Пар](frames/battle-steam-victory.webp) · [Гроза](frames/battle-storm-victory.webp) |

Верхний и нижний проходы, бордюры и повороты различимы со штатной камеры. Основания и силуэты башен читаются на фоне тёмной воды. В крупных планах кладка доходит под порог ворот и основание Сердца, поверхность травы стыкуется со скальным поясом. Проверка лучами через каждые 0,05 единицы маршрута подтверждает сплошную галерею. Все восемь площадок на плато лежат вне маршрута и вне воды.

Геометрия острова, дорога, стеллажи и текстура ряби созданы процедурно для VEILWARD в этом PR 10.12.2026. Каменная кладка, ворота, Сердце и декор используют штатные ассеты концептов A/B. `VEILWARD → Rebuild Sunken Archive Mission` собирает окружение и связывает его с Battle. Вода использует штатный URP Unlit. Проверены импорт, ссылки и повторная пересборка. [Происхождение базовых ассетов](../../../ArtSource/InkAndLanterns/Battlefield/PROVENANCE.md) · [Сравнение пересборки](roundtrip.txt)

### Quality Gates

- Static **38/38**, включая проверку версии Unity, пакетов, соответствия `.meta`, уникальности GUID и сборок. [Static](reports/Static.txt)
- Полный EditMode **1498/1498**, включая REG214, состав волн, параметры Роя v2 и обе команды пересборки. [EditMode](reports/EditMode.xml.gz)
- Полный графический PlayMode **237/237**. Целевой прогон **18/18**. Запись и новый процесс Continue **1/1** каждый. В отчётах ноль падений, пропусков и неопределённых результатов. [PlayMode](reports/PlayMode.xml.gz) · [Целевой PlayMode](reports/Focused.xml.gz)
- `IosBuild.ValidateProject` проверил сцены и ссылки. При повторной сборке совпали 26/26 файлов после удаления концевых пробелов в новых текстовых ассетах. `git diff --check` прошёл.

После добавления SA-05 прошли Static **38/38**, EditMode **1498/1498**, целевой PlayMode **1/1** и полный графический PlayMode **238/238**. Первые два полных прогона дали **237/238**. В одном упала проверка времени затухания музыки, в другом — проверка отображения попаданий гибридов во время анимации. Оба падения произошли до выполнения SA-05. Событие перехода совпало во всех прогонах. [Static](reports/Static-Bend.txt) · [EditMode](reports/EditMode-Bend.xml.gz) · [Полный PlayMode](reports/PlayMode-Bend.xml.gz) · [Первый прогон](reports/PlayMode-Bend-First.xml.gz) · [Второй прогон](reports/PlayMode-Bend-Second.xml.gz)

### Воспроизведение

```bash
results="$PWD/TestResults/SunkenArchive"
mkdir -p "$results"

unity run . --log-file "$results/Rebuild.log" --no-tail -- \
  -nographics -buildTarget iOS -executeMethod Veilward.Editor.BattleSceneBuilder.RebuildSunkenArchiveMission
unity run . --log-file "$results/Validate.log" --no-tail -- \
  -nographics -buildTarget iOS -executeMethod Veilward.Editor.IosBuild.ValidateProject
unity test . --mode EditMode --output "$results/EditMode.xml" -- \
  -nographics -buildTarget iOS -logFile "$results/EditMode.log"
python3 Scripts/verify_unity_test_results.py "$results/EditMode.xml"

run_play() {
  local name="$1" restart_root="$2" capture="$3"
  shift 3
  local battle="" map=""
  if [[ "$capture" == yes ]]; then
    battle="$results/battle"
    map="$results/map"
  fi
  caffeinate -disu open -W -a "/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app" \
    --env "VEILWARD_ARCHIVE_CAPTURE_DIR=$battle" \
    --env "VEILWARD_ARCHIVE_MAP_CAPTURE_DIR=$map" \
    --env "VEILWARD_ARCHIVE_RESTART_ROOT=$restart_root" \
    --args -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation -runTests -testPlatform PlayMode \
    -testResults "$results/$name.xml" -logFile "$results/$name.log" -screen-width 1600 -screen-height 900 "$@"
  python3 Scripts/verify_unity_test_results.py "$results/$name.xml"
}

profile="$(mktemp -d "$results/restart.XXXXXX")"
run_play StormBend "" yes -testFilter SunkenArchiveMissionPlayModeTests.StormJumpsBetweenOpposingGalleryBranches
run_play Focused "" yes -testFilter 'SunkenArchiveMissionPlayModeTests|CampaignMapPlayModeTests|StormPassMissionPlayModeTests'
run_play Write "$profile" no -testFilter SunkenArchiveMissionPlayModeTests.Restart_WritePreparationBeforeFinal
run_play Continue "$profile" no -testFilter SunkenArchiveMissionPlayModeTests.Restart_ContinuesExactPreparationAndFinishes
run_play PlayMode "" no
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
git diff --check origin/main
```

Бой воспроизводится со штатными командами контроллера и тестовым шагом 30 Гц. Кадры сняты из Game View, крупные планы вырезаны из кадров штатной камеры. PNG перекодированы в WebP командой `cwebp -q 88 -m 6`.

## NOT VERIFIED / BLOCKED

Финальное дизайн-ревью и измерения на физическом iPhone отложены до prerelease QA #53/#54/#55. Для новой карты использованы словесное описание миссии и визуальный стиль принятых ассетов A/B. Отдельный утверждённый визуальный референс Архива отсутствует.
