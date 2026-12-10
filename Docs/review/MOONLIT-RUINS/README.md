# «Лунные руины» · приёмка миссии 6

База `c538fcc` (merge #173). Unity 6000.3.28f1, iOS в Editor, Game View на Metal, macOS 27.0.1 (26A434), arm64, Apple M4 Pro. [Спецификация MR-01–05](../../MOONLIT_RUINS.md)

## VERIFIED

### Бой и баланс

Старт обеих расстановок — 280 золота и 16 ОЗ. Все покупки в строке выполняются слева направо, все башни L1. После волны 3 первая расстановка открывает Камень, вторая — Прилив. Печать Разрыва не применяется.

| Волна | Ветер + Камень | Пламя + Прилив |
| --- | --- | --- |
| 1 | Gale (−5,0), (−4,0), (−2,0) | Flame (−4,0), (−2,0), (0,0), (4,0) |
| 2 | Gale (−2,1) | Flame (−1,1) |
| 3 | Gale (0,1) | Flame (4,−1) |
| 4 | Stone (−1,1), (2,−1) | Tide (−2,1), Steam (4,2) |
| 5 | Stone (0,0), Gale (4,0) | Steam (3,−1) |
| 6 | Stone (3,−1), Gale (4,2) | Steam (6,0), Tide (2,0) |

| Волна | Состав | ОЗ, Ветер / Пламя | Утечки, Ветер / Пламя | Золото после волны, Ветер / Пламя |
| --- | --- | --- | --- | --- |
| 1 | 6 Теней | 16 / 16 | 0 / 0 | 146 / 106 |
| 2 | 8 Теней | 16 / 16 | 0 / 0 | 190 / 160 |
| 3 | 10 Теней | 16 / 16 | 0 / 0 | 252 / 232 |
| 4 | 7 Теней, 3 бронированных Тени, 3 Летуна | 16 / 16 | 0 / 0 | 241 / 231 |
| 5 | 7 Теней, 5 бронированных Теней, 4 Летуна | 16 / 16 | 0 / 0 | 267 / 317 |
| 6 | Страж Разрыва, 3 Летуна | 16 / 16 | 0 / 0 | 226 / 276 |

Обе расстановки получили по три звезды. Волна 6 ставит Стража на относительный тик 0 и Летунов на 150, 245 и 340. У Стража 600 ОЗ и броня 5, скорость 1, урон Сердцу 20, награда 50. В первом прохождении Страж погиб на тике 345 при живом Летуне. Бой продолжился до тика 360. В контроле из того же чекпойнта все башни проданы. Летуны обогнали Стража, его прорыв снизил ОЗ Сердца с 13 до 0 и завершил миссию поражением. [Волновой журнал](runs.txt) · [Чекпойнт Ветра](long-fire-wave-six.json) · [Чекпойнт Пламени](heart-defense-wave-six.json)

### Кампания и сейвы

- Победа в Туманных террасах открывает «Следующая миссия». Нажатие начинает первую волну `moonlit-ruins-v1`. Ранее сохранённый рекорд и валидный слот Victory в резервной копии открывают узел 6. Старт с карты и Retry ведут к первой волне.
- Continue из Bootstrap после выхода из процесса восстанавливает подготовку к волне 6, 16 ОЗ, 97 золота, 11 башен и точный content ID. Содержимое исходного слота совпадает побайтно до запуска финала. После Continue финал пройден на три звезды. [Запись](reports/Write.xml.gz) · [Перезапуск](reports/Restart.xml.gz)
- У кампании 18 звёзд. При 5 звёздах первая награда закрыта, при 6 открывается. Повтор результата не прибавляет звёзд.

### Карта кампании

| Состояние | 20:9 EN | 20:9 RU | 16:10 EN | 16:10 RU |
| --- | --- | --- | --- | --- |
| До, сохранённая сцена #173 | [кадр](../MIST-TERRACES/frames/completed-20x9-en.webp) | [кадр](../MIST-TERRACES/frames/completed-20x9-ru.webp) | [кадр](../MIST-TERRACES/frames/completed-16x10-en.webp) | [кадр](../MIST-TERRACES/frames/completed-16x10-ru.webp) |
| После, тот же прогресс 15 звёзд | [кадр](frames/matched-20x9-en.webp) | [кадр](frames/matched-20x9-ru.webp) | [кадр](frames/matched-16x10-en.webp) | [кадр](frames/matched-16x10-ru.webp) |
| После, чистый профиль | [кадр](frames/locked-20x9-en.webp) | [кадр](frames/locked-20x9-ru.webp) | [кадр](frames/locked-16x10-en.webp) | [кадр](frames/locked-16x10-ru.webp) |
| После, все шесть пройдены | [кадр](frames/completed-20x9-en.webp) | [кадр](frames/completed-20x9-ru.webp) | [кадр](frames/completed-16x10-en.webp) | [кадр](frames/completed-16x10-ru.webp) |

На парных кадрах выбраны Туманные террасы. Новый узел стоит ниже них и использует общую линию кампании. Проверены ширина подписей и счётчиков, отсутствие наложения подписи на звёзды Туманных террас, зоны нажатия с тестовыми вставками safe area, замки и звёзды. Game View — 1600×720 и 1600×1000.

### Окружение в Play Mode

| Проверка | Кадры штатной камеры |
| --- | --- |
| Подготовка | [Общий кадр](frames/battle-preparation.webp) · [Площадки у Сердца](frames/battle-heart-build-cells.webp) |
| Предупреждение | [EN](frames/battle-final-preparation-en.webp) · [RU](frames/battle-final-preparation-ru.webp) |
| Финальная волна | [Выход Стража](frames/battle-warden-entrance.webp) · [Обгон Летуном](frames/battle-flyer-overtake.webp) |
| Стыки | [Ворота](frames/battle-gate-joint.webp) · [Дорога к Сердцу](frames/battle-heart-joint.webp) |
| Победы | [Ветер + Камень](frames/battle-long-fire-victory.webp) · [Пламя + Прилив](frames/battle-heart-defense-victory.webp) |

Оба кадра предупреждения сняты после восстановления одного и того же чекпойнта, без переходных эффектов прошлой волны. В сценарии отдельно проверено, что EN-предупреждение появляется сразу после штатного перехода к подготовке. Покрытие плато `BridgeIslandGrass` сохраняет ночной оттенок и не содержит запечённой дороги Святилища.

Проход вдоль разрушенных стен держит врагов в зоне огня на нескольких отрезках вокруг внутренних площадок. У последнего поворота остаются отдельные площадки перехвата. Проверены центр кладки по всей длине, стыки, каменная поверхность под 16 площадками, контраст ворот, дороги, башен и противников.

`VEILWARD → Rebuild Moonlit Ruins Mission` строит кладку по `MoonlitRuins.asset` и привязывает префаб к `Battle.unity`. Плато, утёс, кладка, ворота и Сердце переиспользуют материалы и изображения утверждённых концептов A/B. Ночные варианты материалов, кладка стен из примитивов и текстура луны создаются детерминированно в `BattleEnvironmentBuilder.cs`. Источник и автор новых процедурных элементов — этот PR VEILWARD от 10.12.2026. Сторонние файлы и новые пакеты отсутствуют. Импорт и сериализованные ссылки проверены валидатором. Повторная сборка дала совпадающие SHA-256. [Происхождение базовых ассетов](../../../ArtSource/InkAndLanterns/Battlefield/PROVENANCE.md) · [Хеши](rebuild.sha256)

### Quality Gates

- Полный графический PlayMode на `1e93e1d` прошёл 226/226 без падений, пропусков и неопределённых результатов. Прогон начался 10.12.2026 в 13:06 по Новосибирску и занял 118 секунд. [Полный отчёт PlayMode](reports/PlayMode.xml.gz)
- Static 38/38, проверка версии Unity, пакетов, `.meta`, GUID и сборок PASS. EditMode 1497/1497. Отдельные прогоны Write и Restart 1/1 каждый. [Static](reports/Static.txt) · [EditMode](reports/EditMode.xml.gz)
- Целевой графический PlayMode 11/11. Все пять сценариев «Лунных руин», матрица карты и регрессии Туманных террас прошли на исправленном покрытии. [Отчёт PlayMode](reports/Focused.xml.gz)
- Обе команды #173 сохранены как отдельные кейсы EditMode. Перед каждой пересборкой сдвинуты узлы 4 и 6. После открытия сохранённой сцены весь список позиций совпал. [Лог обеих команд](reports/LayoutRebuild.txt)
- Повторная `Rebuild Moonlit Ruins Mission` сохранила хеши конфигурации, сцен, материалов, текстуры, меша, префаба и их метаданных. `IosBuild.ValidateProject` прошёл проверку состава сцен и ссылок.

### Воспроизведение

```bash
editor="/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity"
unity_app="/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app"
results="$PWD/TestResults/MoonlitRuins"
mkdir -p "$results"

"$editor" -batchmode -quit -projectPath "$PWD" -buildTarget iOS \
  -executeMethod Veilward.Editor.BattleSceneBuilder.RebuildMoonlitRuinsMission -logFile "$results/Rebuild.log"
# Unity переписывает хвостовые пробелы в новых текстовых ассетах и .meta.
python3 - <<'PY_HASH'
from pathlib import Path
manifest = Path("Docs/review/MOONLIT-RUINS/rebuild.sha256")
for entry in manifest.read_text().splitlines():
    path = Path(entry.split(maxsplit=1)[1])
    if path.suffix not in (".png", ".unity"):
        data = path.read_bytes()
        path.write_bytes(b"\n".join(line.rstrip(b" \t\r") for line in data.split(b"\n")))
PY_HASH
shasum -c Docs/review/MOONLIT-RUINS/rebuild.sha256

"$editor" -batchmode -nographics -quit -projectPath "$PWD" -buildTarget iOS \
  -executeMethod Veilward.Editor.IosBuild.ValidateProject -logFile "$results/Validate.log"
"$editor" -batchmode -nographics -projectPath "$PWD" -buildTarget iOS \
  -runTests -testPlatform EditMode -testResults "$results/EditMode.xml" -logFile "$results/EditMode.log"
python3 Scripts/verify_unity_test_results.py "$results/EditMode.xml"

run_play() {
  local name="$1" restart_root="$2"
  shift 2
  caffeinate -disu open -W -a "$unity_app" \
    --env "VEILWARD_MOONLIT_CAPTURE_DIR=$results/final-battle" \
    --env "VEILWARD_MOONLIT_MAP_CAPTURE_DIR=$results/final-map" \
    --env "VEILWARD_MOONLIT_RESTART_ROOT=$restart_root" \
    --args -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation -runTests -testPlatform PlayMode \
    -testResults "$results/$name.xml" -logFile "$results/$name.log" -screen-width 1600 -screen-height 900 "$@"
  python3 Scripts/verify_unity_test_results.py "$results/$name.xml"
}

profile="$(mktemp -d "$results/restart.XXXXXX")"
run_play Write "$profile" -testFilter MoonlitRuinsMissionPlayModeTests.Restart_WritePreparationBeforeFinal
run_play Restart "$profile" -testFilter MoonlitRuinsMissionPlayModeTests.Restart_ContinuesExactPreparationAndFinishes
run_play Focused "" -testFilter 'MoonlitRuinsMissionPlayModeTests|CampaignMapPlayModeTests.MoonlitRuinsMap_UsesSavedTerracesVictoryAndRendersAllSixNodes|MistTerracesMissionPlayModeTests'
run_play PlayMode ""
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
git diff --check origin/main
```

Сценарии баланса запускаются в Play Mode через штатный контроллер боя с фиксированным тестовым тактом 30 Гц. Кадры сняты из Game View, уменьшенные области стыков вырезаны из кадров штатной камеры. PNG перекодированы в WebP командой `cwebp -q 88 -m 6`. После EditMode восстановлена посторонняя сериализация от существующих тестов сборщика, сверены исходные байты сцен и ассетов перед графическим прогоном.

## Независимое ревью

Сверены исходники, отчёты и 22 кадра Play Mode. По замечаниям ревью исправлено покрытие плато, переснята пара EN/RU и обновлён контракт импорта побед. [Результат ревью](technical-review.md)

## Предыдущий прогон

Полный графический PlayMode до правок по ревью дал 219/226. Журнал macOS показывает блокировку экрана в 03:03:16 местного времени, через четыре секунды после начала прогона. Ошибки затронули восстановление звука, ввод Escape и проверку журнала внедрённого сбоя I/O. Причина сбоя проверки журнала отдельно не подтверждена. [Полный отчёт до правок по ревью](reports/PlayMode-219-of-226.xml.gz)

## NOT VERIFIED / BLOCKED

Финальное дизайн-ревью и измерения на физическом iPhone относятся к prerelease QA #53/#54/#55. Кадры редактора проверяют рабочий образ миссии по описанию, в штатном масштабе и на базовых ассетах концептов A/B. Отдельный утверждённый референс для руин и финальная художественная приёмка остаются за владельцем.
