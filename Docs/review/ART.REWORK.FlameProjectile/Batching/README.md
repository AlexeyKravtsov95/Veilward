# FOX-06 · Одна запись меша за кадр залпа Flame

**Результат для #191.** Вылет восьми снарядов теперь требует одной записи вместо восьми. Два шага полёта за один кадр дают одну запись вместо двух. Размер геометрии, точность контакта и число вызовов отрисовки сохранились.

## Как считали

Контроль `2428127c` — версия `09b6e4d7` со счётчиком и сценарием измерения. В `f527bf9a` пул меняет слоты при каждом `Play` и `Advance`. После шагов симуляции, обработки команд и синхронизации `BattleSceneController.LateUpdate` один раз вызывает `FlushMesh`. Он пропускает кадр без изменений. Сброс отменяет запись. При истечении последнего эффекта меш сразу очищается, Renderer выключается.

Счётчик `UploadCount` собран только для Editor. Он увеличивается в `FlameProjectileBatch.Render` после полной записи вершин, UV, цветов и индексов в Unity Mesh. Пустая очистка не загружает геометрию. Счётчик не измеряет передачи данных внутри драйвера Metal. Отдельно проверены `UnityStats` всего Game View.

В Святилище после эпизода L3 сценарий подаёт восемь событий в штатный пул. Уровни 1, 2, 3, 1, 2, 3, 1, 2, общая живая цель. Расстановка источников синтетическая. Симуляция остановлена, камера, освещение, HUD и рендер Battle штатные. В каждом измеряемом кадре сценарий после Update возвращает управление штатному LateUpdate и читает счётчик в конце того же `Time.frameCount`. Независимый PlayMode-тест прогоняет восемь L3 с активным контроллером, в том числе кадр неизменной паузы.

| Фаза | Записей до → после | Вершин Flame | Draw calls | Включено Renderer | Треугольники |
|---|---:|---:|---:|---:|---:|
| Пустой пул | 0 → 0 | 0 | 59 | 50 | 1 365 |
| Восемь Play | 8 → 1 | 128 | 60 | 51 | 1 429 |
| Два Advance по 0,05 с | 2 → 1 | 264 | 60 | 51 | 1 497 |
| Контакт через 0,20 с | 1 → 1 | 312 | 60 | 51 | 1 521 |
| Clear | 0 → 0 | 0 | 59 | 50 | 1 365 |

В обоих разрешениях совпали все десять проб каждой фазы после четырёх пропущенных кадров стабилизации. Атлас занимает 700 064 Б по Profiler в Editor. Восемь L3 при контакте дают максимум 192 треугольника эффекта.

## Стоимость 600 выстрелов

На каждый формат и версию по 10 прогревочных залпов, затем 7 серий по 75 залпов. В залпе восемь Play и 13 шагов по 1/30 с. В новой версии после запуска и каждого шага в интервал Stopwatch входит `FlushMesh`. Это отдельный цикл на основном потоке без ожидания экрана, симуляции, UI и записи файлов. Вылет и десять видимых шагов дают 11 записей на залп, затем очистку и два пустых шага. Итого 1 350 → 825 записей на серию (−38,9%). `GC.GetAllocatedBytesForCurrentThread` дал 0 Б во всех сериях.

| Game View | Медиана до, мс [мин…макс] | Медиана после, мс [мин…макс] | Изменение |
|---|---:|---:|---:|
| 1600×720 | [16,179](20x9/before-series.csv) [16,113…16,441] | [14,480](20x9/after-series.csv) [13,955…14,602] | −10,5% |
| 1600×1000 | [16,284](16x10/before-series.csv) [16,209…16,391] | [14,473](16x10/after-series.csv) [14,021…15,174] | −11,1% |

В таблице сопоставлены изолированные запуски одного и того же теста. В `*-stats.csv` два последних поля повторяют GC и время последней серии. Все семь измерений приведены в `*-series.csv`. Файлы `video-*` содержат отдельный контроль при повторной съёмке ×1 и ×2, он не входит в эти медианы.

## Кадры и данные Play Mode

| Формат | Исходный залп | После правки | Записи меша | Game View |
|---|---|---|---|---|
| 20:9 | [PNG](20x9/before.png) | [PNG](20x9/after.png) | [До](20x9/before-uploads.csv) · [после](20x9/after-uploads.csv) | [До](20x9/before-stats.csv) · [после](20x9/after-stats.csv) |
| 16:10 | [PNG](16x10/before.png) | [PNG](16x10/after.png) | [До](16x10/before-uploads.csv) · [после](16x10/after-uploads.csv) | [До](16x10/before-stats.csv) · [после](16x10/after-stats.csv) |

В обеих парах видны все восемь вылетов. Один проходит на фоне башни. [Сравнение RGB](pixels.csv) показало отличия в области башни на 45 из 1 152 000 пикселей и на 94 из 1 600 000 соответственно. Снимки не идентичны побайтно.

Повторно сняты 14 игровых эпизодов × 4 фазы × 2 формата. Все 112 строк координат и состояния совпали с предыдущими [20:9](../20x9/After/frames.csv) и [16:10](../16x10/After/frames.csv). При 26 контактах с живой целью ошибка меньше 1 px, два смертельных попадания сверены отдельно. Журналы четырёх повторных записей Обсерватории на ×1 и ×2 совпали с прежними на 1 440 кадрах, включая Flame и Stone. [Контрольные суммы CSV](traces.csv) вычислены без заголовка для frames и с заголовком для журналов боя. Опубликованные ранее ролики сохранены. Сверка журналов не проверяет попиксельное совпадение видео.

## VERIFIED

- [Контроль](tests/Before.xml.gz) и [парная съёмка](tests/Paired.xml.gz) по 1/1. [Выборочный EditMode](tests/Focused.xml.gz) 95/95 и [PlayMode с видео](tests/After.xml.gz) 17/17.
- [Полный EditMode](tests/EditMode.xml.gz) 1 583/1 583, [полный PlayMode](tests/PlayMode.xml.gz) 284/284. Пропущенных и неопределённых нет. Новые тесты покрывают финальную геометрию после нескольких подшагов, отмену до показа, очистку и паузу. [Сеанс и вывод Unity](tests/session.csv) подтверждены во всех 137 пробах интервала NUnit с 12:34:50 до 12:37:18 UTC 13 декабря 2026 года.
- [Верификация XML](tests/verifier.txt) до упаковки и после распаковки, [статические проверки](tests/static.txt), контрольные суммы Flame и Stone и `git diff --check`. Состав существующих тестов сохранён.

## NOT VERIFIED / BLOCKED

Замеры получены в Unity Editor. Время на GPU и мобильных устройствах, нагрев и APK не проверялись. Проверка на устройствах отложена до финального дизайн-ревью.

## Повторение

macOS 27.0.1 arm64, Apple M4 Pro, Metal, Unity 6000.3.28f1, цель iOS. [Параметры запуска, наблюдатель аудио и порядок проверки сериализации](../REPRODUCE.md). Команды выполнялись по очереди в текущем checkout. Для повтора с готовой ветки работать с чистыми отслеживаемыми файлами, без запущенной Unity, в новом каталоге результатов. Проверять diff после каждого прогона и отделять побочную сериализацию Editor.

```bash
set -eu
git status -sb
ps -axo pid,comm | grep Unity || true
branch=$(git branch --show-current)
f=$(mktemp -d)
e=Docs/review/ART.REWORK.FlameProjectile
cp Docs/review/ART.REWORK.EnemyGrounding/tests/{run,play.sh,audio.c} "$f/"
chmod +x "$f"/{run,play.sh}
clang "$f/audio.c" -framework CoreAudio -o "$f/audio"
git switch --detach 2428127c
VEILWARD_FOX="$f/Before" "$f/run" Before play -testFilter FoxFirePlayModeTests.FlameAttacks
git diff --stat
git switch "$branch"
"$f/run" Focused edit -testFilter 'FlameProjectileTests;StoneProjectileTests;BasicProjectileTests;EnemyGroundingTests;InkBattleArtTests'
VEILWARD_FOX="$f/After" VEILWARD_FOX_VIDEO=1 "$f/run" After play -testFilter 'FoxFirePlayModeTests;StoneProjectilePlayModeTests;ProductionFlameProjectilePlayModeTests;BossPlayModeTests'
VEILWARD_FOX="$f/Paired" "$f/run" Paired play -testFilter FoxFirePlayModeTests.FlameAttacks
"$f/run" EditMode edit
git diff --stat
"$f/play.sh"
git diff --stat
node "$e/Batching/check.mjs" "$f" "$e" "$f/evidence"
shasum -a 256 -c "$e/tests/roundtrip.sha256"
shasum -a 256 -c Docs/review/ART.REWORK.StoneProjectile/tests/roundtrip.sha256
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
mkdir -p "$f/unpacked"
for name in Before Paired Focused After EditMode PlayMode; do
  python3 Scripts/verify_unity_test_results.py "$f/$name.xml"
  gzip -dc "$e/Batching/tests/$name.xml.gz" > "$f/unpacked/$name.xml"
done
python3 Scripts/verify_unity_test_results.py "$f/unpacked"
git diff --check
git diff --check 09b6e4d7 HEAD
git diff --check 283847bc HEAD
```

[Скрипт сверки](check.mjs) использует Node и ffmpeg, проверяет CSV обеих версий и сравнивает пары исходных PNG по RGB. В XML домашний каталог заменён на `~`. Локальные исходники измерений, снимки и видеокадры сохранены в `TestResults/FlameRework/Batching`.
