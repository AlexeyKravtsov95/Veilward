# MAP.REWORK.3 · Финал кампании

[Сравнение с ползунком](index.html) · [Наблюдения и память](REPORT.md) · [Команды, хеши и XML](REPRODUCE.md) · [Исходники и запросы](../../../ArtSource/FinalIslands/README.md)

В каждой паре слева текущая игра из #198, справа новая локация. Для сравнения в исходном размере откройте index.html локально. Ползунок и выбор сцены работают без сети.

## 08 · Затопленный архив

![Архив до и после](views/8-20x9-start.jpg)

[Эскиз и кадр](views/8-concept.jpg) · [Разметка](before/20x9/8/layout.svg) · [Штатная волна 3](after/events/8-regular.jpg) · [Вход, разворот и пост](views/8-joints.jpg) · [Соседи L3](views/8-hybrids.jpg) · [Видео](8.mp4)

[Гроза v1](after/history/battle-storm-cross-bend.jpg) на пятой волне из 12 существ Роя. Тик волны 217, общий 2957, переход 1 с ID 32 (0,049, −1) на ID 40 (0,554, 1). [Отдельный слот v4](after/events/8-storm.jpg) на тике 217 дал те же координаты и переход 1 с ID 4 на ID 12. Урон в обоих случаях 11. Снимки через два тика после события. На шестой волне 13 бронированных Теней выходят с интервалом 82 тика. [Первый выход](after/20x9/8/wave16.jpg) · [Маршрут](after/16x10/8/wave360.jpg).

## 09 · Алые врата

![Крепость до и после](views/9-20x9-start.jpg)

[Эскиз и кадр](views/9-concept.jpg) · [Разметка](before/20x9/9/layout.svg) · [Штатная волна 3](after/events/9-regular.jpg) · [Вход, поворот и бастион](views/9-joints.jpg) · [Соседи L3](views/9-hybrids.jpg) · [Видео](9.mp4)

Шестая волна v4 включает 5 бронированных Теней, 18 существ Роя, 6 Летунов. На пяти соседних башнях L2 результаты каждого запуска совпали на [базе](tests/CrimsonBase.xml.gz) и [новой карте](tests/Events2.xml.gz). Это воспроизводимый тестовый слот.

| Момент Печати | Исход | Убито | ОЗ | Тик победы | Кадры на тике 295 |
|---|---|---:|---:|---:|---|
| 125 · по броне | Победа | 22 | 9 | 547 | [До](before/events/9-125-295.jpg) · [После](after/events/9-125-295.jpg) |
| 291 · по второй группе | Победа | 29 | 16 | 420 | [До](before/events/9-291-295.jpg) · [После](after/events/9-291-295.jpg) |
| Без применения | Победа | 21 | 8 | 609 | [До](before/events/9-0-295.jpg) · [После](after/events/9-0-295.jpg) |

[Раннее применение v4](after/events/9-125-129.jpg) попало по четырём бронированным. На тике 291 способность ещё перезаряжалась. У v1 своя расстановка и результаты в FinalWave_EarlyAndLateSealUseTheSameTowers. Там [ранний вариант](after/history/battle-early-victory.jpg) оставил 12 ОЗ, [поздний](after/history/battle-late-seal.jpg) — 16. Контроль FinalWave_DifferentDeploymentWinsWithoutSeal входит в полный PlayMode.

## 10 · Последняя печать

![Финал до и после](views/10-20x9-start.jpg)

[Эскиз и кадр](views/10-concept.jpg) · [Разметка](before/20x9/10/layout.svg) · [Штатная волна 3](after/events/10-regular.jpg) · [Вход, поворот и алтарь](views/10-joints.jpg) · [Соседи L3](views/10-hybrids.jpg) · [Видео](10.mp4)

[Волна 5 со смешанной группой](after/events/10-mixed.jpg). В финале после 14 существ Роя [выходит Страж](after/20x9/10/boss.jpg), его [обгоняют Летуны](after/16x10/10/overtake.jpg), всего их шесть. [Отдельный тест](after/events/10-warden-fell.jpg) проверил продолжение боя на тике 225 при гибели Стража и оставшейся цели, последний выход на тике 290. На обычной экономике v4 получены [победа RU](after/events/10-result-ru.jpg) и [победа EN](after/events/10-result-en.jpg). [Отказ записи RU](after/history/20x9-ru-save-failed.jpg) · [EN](after/history/16x10-en-save-failed.jpg) · [Возврат к узлу 10](after/history/after-return-page-2.jpg) проверены на временном профиле исторической версии.

## Сердце между двумя башнями

Отдельный прогон шестой волны v4 на двух башнях Gale первого уровня. При прорыве на обеих картах осталось 15 ОЗ. При подходе Стража он частично закрывает дальнюю башню и край настила, кристалл виден справа от него. Крупные гибриды L3 показаны отдельно в разделах карт.

| Событие | Тик | 1600×720 | 1600×1000 |
|---|---:|---|---|
| Прорыв между (4,0) и (4,−2) у бастиона | 351 | [Кадр](after/events/20x9/9-occupied-leak.jpg) | [Кадр](after/events/16x10/9-occupied-leak.jpg) |
| Прорыв между (4,0) и (4,2) у алтаря | 256 | [Кадр](after/events/20x9/10-occupied-leak.jpg) | [Кадр](after/events/16x10/10-occupied-leak.jpg) |
| Выход Стража на настил | 472 | [Кадр](after/events/20x9/10-occupied-warden.jpg) | [Кадр](after/events/16x10/10-occupied-warden.jpg) |

## Сопоставимые кадры v4

| Карта и формат | Подготовка | Все клетки | Волна 6 · тик 300 | Тик 300 ×2 | Кадры и CSV |
|---|---|---|---|---|---|
| 8 · 20x9 | [Пара](views/8-20x9-start.jpg) · [640](views/8-20x9-start-small.jpg) | [Пара](views/8-20x9-full.jpg) · [640](views/8-20x9-full-small.jpg) | [Пара](views/8-20x9-wave300.jpg) · [640](views/8-20x9-wave300-small.jpg) | [До](before/20x9/8/fast300.jpg) · [После](after/20x9/8/fast300.jpg) | [До](before/20x9/8) · [После](after/20x9/8) |
| 8 · 16x10 | [Пара](views/8-16x10-start.jpg) · [640](views/8-16x10-start-small.jpg) | [Пара](views/8-16x10-full.jpg) · [640](views/8-16x10-full-small.jpg) | [Пара](views/8-16x10-wave300.jpg) · [640](views/8-16x10-wave300-small.jpg) | [До](before/16x10/8/fast300.jpg) · [После](after/16x10/8/fast300.jpg) | [До](before/16x10/8) · [После](after/16x10/8) |
| 9 · 20x9 | [Пара](views/9-20x9-start.jpg) · [640](views/9-20x9-start-small.jpg) | [Пара](views/9-20x9-full.jpg) · [640](views/9-20x9-full-small.jpg) | [Пара](views/9-20x9-wave300.jpg) · [640](views/9-20x9-wave300-small.jpg) | [До](before/20x9/9/fast300.jpg) · [После](after/20x9/9/fast300.jpg) | [До](before/20x9/9) · [После](after/20x9/9) |
| 9 · 16x10 | [Пара](views/9-16x10-start.jpg) · [640](views/9-16x10-start-small.jpg) | [Пара](views/9-16x10-full.jpg) · [640](views/9-16x10-full-small.jpg) | [Пара](views/9-16x10-wave300.jpg) · [640](views/9-16x10-wave300-small.jpg) | [До](before/16x10/9/fast300.jpg) · [После](after/16x10/9/fast300.jpg) | [До](before/16x10/9) · [После](after/16x10/9) |
| 10 · 20x9 | [Пара](views/10-20x9-start.jpg) · [640](views/10-20x9-start-small.jpg) | [Пара](views/10-20x9-full.jpg) · [640](views/10-20x9-full-small.jpg) | [Пара](views/10-20x9-wave300.jpg) · [640](views/10-20x9-wave300-small.jpg) | [До](before/20x9/10/fast300.jpg) · [После](after/20x9/10/fast300.jpg) | [До](before/20x9/10) · [После](after/20x9/10) |
| 10 · 16x10 | [Пара](views/10-16x10-start.jpg) · [640](views/10-16x10-start-small.jpg) | [Пара](views/10-16x10-full.jpg) · [640](views/10-16x10-full-small.jpg) | [Пара](views/10-16x10-wave300.jpg) · [640](views/10-16x10-wave300-small.jpg) | [До](before/16x10/10/fast300.jpg) · [После](after/16x10/10/fast300.jpg) | [До](before/16x10/10) · [После](after/16x10/10) |

## VERIFIED

[Static](tests/static.txt) 38/38 · [EditMode](tests/EditMode.xml.gz) 1697/1697 · [графический PlayMode](tests/PlayMode.xml.gz) 327/327. Пропущенных и неопределённых результатов нет.

- В 1600×720 и 1600×1000 совпали 18 файлов геометрии, камеры, света и ввода. Проверены 60 из 60 циклов выбора, установки и повторного выбора по ID. Геометрия настила, порядок отрисовки, сухая опора и обе кромки пути проверены в Unity. На 30 основаниях по 32 761 точке и на трёх дорожных мешах минимальная билинейная альфа 0,9843 при пороге 0,95. Дополнительно проверена принадлежность сухой области по контурам на рисунках.
- Новый процесс прочитал слоты v4 и исторические слоты. Проверены выбор после третьей волны, однократный Дар, Retry, Next, возврат к узлу 10 и сохранение результата. Подробности и границы сценариев приведены в [журнале](REPRODUCE.md).
- [До](before/waves.csv) и [после](after/waves.csv) совпали все 27 полей в 18 строках HYBRID.3. Все три победы с 16 ОЗ и 3★. Съёмочные бои с дополнительным золотом исключены.
- По два запуска сборки каждого окружения и ValidateProject. Совпали 50 из 50 SHA-256, включая метаданные, сцену Battle и маршруты. [Сравнение](tests/compare.py) проверяет также девять PNG и 32 группы замеров.

## NOT VERIFIED / BLOCKED

Владелец ещё не утвердил художественный результат и права на распространение новых материалов. В плотном бою остаются прежние пересечения полос ОЗ. При первом входе на карту 1 в Editor добавилось 27,23 МиБ текстур Battlefield. [Профиль](REPORT.md) отделяет эти данные от расчёта ASTC. Память, частота кадров и читаемость на TECNO Spark 40 и Honor Pad X8a относятся к ANDROID.CLOSED.RC.1. Сборка APK/AAB, публикация и слияние в этот этап не входят.
