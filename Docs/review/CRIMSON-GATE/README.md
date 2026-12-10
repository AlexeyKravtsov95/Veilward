# «Алые врата» · приёмка миссии 9

База `fd2a2eb` после #176. Unity 6000.3.28f1, iOS в Editor, Game View на Metal, macOS 27.0.1 (26A434), arm64. [Спецификация CG-01–04](../../CRIMSON_GATE.md)

## VERIFIED

### Бой и баланс

У Сердца 16 ОЗ. Стартовый запас — 205 золота, бонус за волну — 100. При бонусе 68 полное здоровье к концу четвёртой волны не сохранил ни один из 56 дошедших до неё прогонов. После перехода к 100 золота стало хватать на башню и улучшение перед четвёртой волной. В раннем варианте эта волна содержала семь бронированных Теней с интервалом 56 тактов. В принятом варианте пять Теней идут с интервалом 92 такта, чтобы игрок успевал оценить работу обороны перед плотным финалом.

| Волна | Состав |
| --- | --- |
| 1 | 5 Теней |
| 2 | 6 Теней и 2 Летуна |
| 3 | 9 Роя |
| 4 | 5 бронированных Теней |
| 5 | 11 Роя, затем 4 Летуна |
| 6 | 5 бронированных Теней (такты 0–128, шаг 32), 18 Роя (190–292, шаг 6) и 6 Летунов (215–270, шаг 11) |

Бронированная Тень и Рой используют параметры Архива. Летун использует параметры Грозового перевала. На первой волне выбирается Ветер, после третьей — Прилив. Команды для каждой волны применяются слева направо в подготовке. Координаты в журнале и таблице относятся к осям X и Z игрового мира.

| Волна | Раннее и позднее применение | Победа без Печати |
| --- | --- | --- |
| 1 | Ветер (−4, 0) и (−2, 0) | Ветер (−2, 0) и (−1, 0) |
| 2 | Ветер (−1, 0) | Ветер (1, 0) |
| 3 | Ветер (−2, 0) → II | Ветер (−1, 0) → II |
| 4 | Гроза (0, 0) → II | Гроза (0, 0) → II |
| 5 | Прилив (4, 0) | Прилив (−5, 0) |
| 6 | Ветер (4, −2), Ветер (−2, 0) → III | Ветер (4, −2), Ветер (−1, 0) → III |

| Финал | Такт волны / забега и точка | Попадания Печати | Утечки | ОЗ Сердца | Звёзды |
| --- | --- | --- | --- | --- | --- |
| Поздняя Печать | 291 / 2127, (−3, 0) | 11 врагов Роя и 3 Летуна убиты. 2 бронированные Тени потеряли по 115 ОЗ и выжили. Всего 853 ОЗ урона. | 0 | 16 | 3 |
| Ранняя Печать | 125 / 1961, (−3,8, −0,5) | 3 бронированные Тени потеряли по 115 ОЗ и выжили. | 4 | 12 | 2 |
| Другая расстановка | Печать не применялась | — | 6 | 8 | 2 |

До финала все три прогона сохранили 16 ОЗ. Чекпойнты подготовки для раннего и позднего применения совпали. При раннем применении на 291-м такте в радиусе точки поздней Печати уже были 11 врагов Роя и 3 Летуна. До готовности оставалось 434 такта из 600, интерфейс отклонил вход в прицеливание. [Журнал с ID, координатами, попаданиями и экономикой](runs.txt) · [Чекпойнт сравнения](seal-wave-six.json) · [Чекпойнт без Печати](no-seal-wave-six.json)

### Карта кампании и сейвы

| Вторая страница | 20:9 EN | 20:9 RU | 16:10 EN | 16:10 RU |
| --- | --- | --- | --- | --- |
| До, после #176 | [кадр](../SUNKEN-ARCHIVE/frames/20x9-en-page-2.webp) | [кадр](../SUNKEN-ARCHIVE/frames/20x9-ru-page-2.webp) | [кадр](../SUNKEN-ARCHIVE/frames/16x10-en-page-2.webp) | [кадр](../SUNKEN-ARCHIVE/frames/16x10-ru-page-2.webp) |
| После, выбран узел 9 | [кадр](frames/20x9-en-page-2.webp) | [кадр](frames/20x9-ru-page-2.webp) | [кадр](frames/16x10-en-page-2.webp) | [кадр](frames/16x10-ru-page-2.webp) |

На второй странице видны узлы 7–9. Координаты нового узла — (0,81, 0,28). В обеих пропорциях проверены названия, отсутствие наложений, выделение и доступные области тапа. До победы в Архиве виден замок. После победы доступны «Следующая миссия» и «Начать». Проверены старый рекорд, победа из резервного слота без отдельного рекорда и сохранение выбранного узла при возврате из иллюстрации. Retry начинает чистую первую подготовку. Continue в новом процессе через Bootstrap и главное меню восстанавливает `crimson-gate-v1` с полным DTO подготовки шестой волны. Слот до запуска боя совпадает побайтно. В том же процессе забег завершился на три звезды, после чего Retry запустил чистую первую подготовку. Максимум кампании — 27 звёзд, первая иллюстрация открывается за 6.

### Окружение в Play Mode

| Проверка | Кадры штатной камеры |
| --- | --- |
| Подготовка | [Первый поворот и подход к Сердцу](frames/battle-late-preparation.webp) |
| Финальная группа | [Тени, Рой и Летуны перед Печатью](frames/battle-mixed-group.webp) · [Кадр попадания](frames/battle-late-seal.webp) |
| Стыки | [Дорога у порога ворот](frames/battle-gate-joint.webp) · [Дорога у ступеней Сердца](frames/battle-heart-joint.webp) |
| Результаты | [Поздняя Печать](frames/battle-late-victory.webp) · [Ранняя Печать](frames/battle-early-victory.webp) · [Без Печати](frames/battle-no-seal-victory.webp) |

Светлая дорога отделяет тёмно-красные скалы от игровых площадок. У Роя видны светлые маски у входа и на повороте. Летуны выделяются светлыми крыльями на фоне скал и движутся над плотной наземной группой. Бронированные Тени читаются по серому панцирю. В точке применения силуэты частично перекрываются в плотной группе, разнести их помогают высота Летунов и шкалы здоровья. Кладка проходит под створом ворот и подходит к ступеням Сердца. Лучи по центру маршрута через каждые 0,05 единицы проверяют сплошную дорогу и отсутствие пересечения скалами. Все девять строительных клеток лежат на плато за пределами дороги и скал.

Дорога, плато, красный скальный пояс, выступы и парапеты созданы процедурным генератором VEILWARD в этой ветке 10.12.2026. Сборщик использует материалы и текстуры существующих карт, ворота и Сердце концепта A, фон концепта B и штатные каменные фонари. Новых внешних источников, пакетов и шейдеров нет. Команда `VEILWARD → Rebuild Crimson Gate Mission` собирает окружение и связывает его с Battle. [Происхождение базовых ассетов](../../../ArtSource/InkAndLanterns/Battlefield/PROVENANCE.md)

### Quality Gates

- Static **38/38**, включая проверку версии Unity, пакетов, соответствия `.meta`, уникальности GUID и сборок. [Static](reports/Static.txt)
- Полный EditMode **1499/1499**, включая REG214, состав финала, параметры выпущенных врагов и сохранение координат при обеих пересборках. [EditMode](reports/EditMode.xml.gz)
- Полный графический PlayMode **243/243**. Целевой PlayMode **19/19**. Запись и новый процесс Continue с последующим Retry **1/1** каждый. Во всех отчётах ноль падений, пропусков и неопределённых результатов. [PlayMode](reports/PlayMode.xml.gz) · [Целевой PlayMode](reports/Focused.xml.gz) · [Запись](reports/Write.xml.gz) · [Новый процесс](reports/Continue.xml.gz)
- `IosBuild.ValidateProject` прошёл проверку сцен и ссылок. Сравнение двух последовательных сборок окружения даёт 28/28 совпадений, включая обе сцены. `git diff --check` прошёл. [Пересборка и координаты](roundtrip.txt) · [Контрольные суммы](rebuild.sha256)

### Воспроизведение

```bash
results="$PWD/TestResults/CrimsonGate"
mkdir -p "$results"

unity run . --log-file "$results/Rebuild.log" --no-tail -- \
  -nographics -buildTarget iOS -executeMethod Veilward.Editor.BattleSceneBuilder.RebuildCrimsonGateMission
unity run . --log-file "$results/Validate.log" --no-tail -- \
  -nographics -buildTarget iOS -executeMethod Veilward.Editor.IosBuild.ValidateProject
awk '{print $2}' Docs/review/CRIMSON-GATE/rebuild.sha256 | tar -cf "$results/pre-editmode-assets.tar" -T -
unity test . --mode EditMode --output "$results/EditMode.xml" -- \
  -nographics -buildTarget iOS -logFile "$results/EditMode.log"
python3 Scripts/verify_unity_test_results.py "$results/EditMode.xml"
tar -xf "$results/pre-editmode-assets.tar"
shasum -c Docs/review/CRIMSON-GATE/rebuild.sha256

run_play() {
  local name="$1" restart_root="$2" capture="$3"
  shift 3
  local battle="" map=""
  if [[ "$capture" == yes ]]; then
    battle="$results/battle"
    map="$results/map"
  fi
  caffeinate -disu open -W -a "/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app" \
    --env "VEILWARD_CRIMSON_GATE_CAPTURE_DIR=$battle" \
    --env "VEILWARD_CRIMSON_GATE_MAP_CAPTURE_DIR=$map" \
    --env "VEILWARD_CRIMSON_GATE_RESTART_ROOT=$restart_root" \
    --args -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation -runTests -testPlatform PlayMode \
    -testResults "$results/$name.xml" -logFile "$results/$name.log" -screen-width 1600 -screen-height 900 "$@"
  python3 Scripts/verify_unity_test_results.py "$results/$name.xml"
}

profile="$(mktemp -d "$results/restart.XXXXXX")"
run_play Focused "" yes -testFilter 'CrimsonGateMissionPlayModeTests|CampaignMapPlayModeTests|SunkenArchiveMissionPlayModeTests'
run_play Write "$profile" no -testFilter CrimsonGateMissionPlayModeTests.Restart_WritePreparationBeforeFinal
run_play Continue "$profile" no -testFilter CrimsonGateMissionPlayModeTests.Restart_ContinuesExactPreparationAndFinishes
run_play PlayMode "" no
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
git diff --check origin/main
```

Для запуска графического PlayMode восстановлены контрольные байты сцен и материалов после перезаписи действующими EditMode-проверками сборщиков. При открытии графического Editor Unity заново сериализовала служебное поле `_Color` и пробелы в шести материалах. `_BaseColor` и ссылки остались побайтно прежними. В PR включены файлы из проверенной повторной сборки.

Бой воспроизводится со штатными игровыми командами и фиксированным шагом 30 Гц. Крупные планы вырезаны из кадров штатной камеры. PNG перекодированы в WebP командой `cwebp -q 88 -m 6`.

## NOT VERIFIED / BLOCKED

Финальное дизайн-ревью и измерения на физическом iPhone отложены до prerelease QA #53/#54/#55. Визуальный рабочий референс — описание крепостной дороги и утверждённые базовые ассеты A/B. Для «Алых врат» отдельный утверждённый визуальный референс отсутствует.
