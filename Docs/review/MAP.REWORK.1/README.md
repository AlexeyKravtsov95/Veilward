# MAP.REWORK.1 · Три дневных острова

[Открыть сравнение локально](index.html) · [Протокол и замеры](REPORT.md) · [Команды](REPRODUCE.md) · [Исходники и права](../../../ArtSource/DayIslands/README.md)

Слева игровая база `545d0f7f`, справа результат. Оба кадра получены в Unity Play Mode 6000.3.28f1. В локальной галерее можно двигать разделитель, менять формат и выбирать состояние боя. Эскизы — отдельные иллюстрации с условными обозначениями.

### 01 · Святилище над облаками

![Святилище до и после](views/1-20x9-start.jpg)

[Эскиз и кадр](views/1-concept.jpg) · [Разметка](before/20x9/1/layout.svg) · [Бой](1.mp4) · [Ворота](views/1-gate.jpg) · [Оба изгиба, ступени и каскады](views/1-route.jpg) · [Лис](after/20x9/1/hint.jpg) · [Охват дороги](after/20x9/1/fox.jpg) · [Печать](after/20x9/1/seal.jpg)

### 02 · Мост между островами

![Мост до и после](views/2-20x9-start.jpg)

[Эскиз и кадр](views/2-concept.jpg) · [Разметка](before/20x9/2/layout.svg) · [Бой](2.mp4) · [Ворота](views/2-gate.jpg) · [Устои, Страж и алтарь](views/2-route.jpg) · [Летун в тестовой волне](views/2-flyer.jpg) · [Страж на мосту](after/20x9/2/wave540.jpg)

### 04 · Сад ветров

![Сад ветров до и после](views/4-20x9-start.jpg)

[Эскиз и кадр](views/4-concept.jpg) · [Разметка](before/20x9/4/layout.svg) · [Бой](4.mp4) · [Ворота](views/4-gate.jpg) · [Прямая, разворот и проход под лопастями](views/4-route.jpg)

### Сопоставимые кадры с HUD

В каждой ячейке доступны пара и уменьшенная до 640 px копия результата. Превью не заменяют просмотр на устройстве.

| Карта и размер | Подготовка | Последняя волна ×1, тик 360 | Все клетки | ×2, тик 360 | Исходные кадры и CSV |
|---|---|---|---|---|---|
| 1 · 1600×720 | [Пара](views/1-20x9-start.jpg) · [640](views/1-20x9-start-small.jpg) | [Пара](views/1-20x9-wave360.jpg) · [640](views/1-20x9-wave360-small.jpg) | [Пара](views/1-20x9-full.jpg) · [640](views/1-20x9-full-small.jpg) | [Бой](after/20x9/1/fast360.jpg) | [До](before/20x9/1) · [После](after/20x9/1) |
| 1 · 1600×1000 | [Пара](views/1-16x10-start.jpg) · [640](views/1-16x10-start-small.jpg) | [Пара](views/1-16x10-wave360.jpg) · [640](views/1-16x10-wave360-small.jpg) | [Пара](views/1-16x10-full.jpg) · [640](views/1-16x10-full-small.jpg) | [Бой](after/16x10/1/fast360.jpg) | [До](before/16x10/1) · [После](after/16x10/1) |
| 2 · 1600×720 | [Пара](views/2-20x9-start.jpg) · [640](views/2-20x9-start-small.jpg) | [Пара](views/2-20x9-wave360.jpg) · [640](views/2-20x9-wave360-small.jpg) | [Пара](views/2-20x9-full.jpg) · [640](views/2-20x9-full-small.jpg) | [Бой](after/20x9/2/fast360.jpg) | [До](before/20x9/2) · [После](after/20x9/2) |
| 2 · 1600×1000 | [Пара](views/2-16x10-start.jpg) · [640](views/2-16x10-start-small.jpg) | [Пара](views/2-16x10-wave360.jpg) · [640](views/2-16x10-wave360-small.jpg) | [Пара](views/2-16x10-full.jpg) · [640](views/2-16x10-full-small.jpg) | [Бой](after/16x10/2/fast360.jpg) | [До](before/16x10/2) · [После](after/16x10/2) |
| 4 · 1600×720 | [Пара](views/4-20x9-start.jpg) · [640](views/4-20x9-start-small.jpg) | [Пара](views/4-20x9-wave360.jpg) · [640](views/4-20x9-wave360-small.jpg) | [Пара](views/4-20x9-full.jpg) · [640](views/4-20x9-full-small.jpg) | [Бой](after/20x9/4/fast360.jpg) | [До](before/20x9/4) · [После](after/20x9/4) |
| 4 · 1600×1000 | [Пара](views/4-16x10-start.jpg) · [640](views/4-16x10-start-small.jpg) | [Пара](views/4-16x10-wave360.jpg) · [640](views/4-16x10-wave360-small.jpg) | [Пара](views/4-16x10-full.jpg) · [640](views/4-16x10-full-small.jpg) | [Бой](after/16x10/4/fast360.jpg) | [До](before/16x10/4) · [После](after/16x10/4) |

Контрольные сцены 3 и 5 после переходов 1 → 2 → 3 → 4 → 5 → 1 доступны в галерее. [Обсерватория до](before/20x9/3/start.jpg) и [после](after/20x9/3/start.jpg), [Террасы до](before/20x9/5/start.jpg) и [после](after/20x9/5/start.jpg).

## VERIFIED

На обоих форматах совпали параметры сцены, маршруты, 81 + 15 + 15 клеток и повторное выделение построек. [Эталонные 20 волн](waves.csv) совпали с HYBRID.3. [Два прохода сборки](tests) дали одинаковые хеши 48 файлов. Полные EditMode 1673/1673 и PlayMode 318/318 прошли без пропусков. [Проверки и XML](REPRODUCE.md) · [Замеры и ограничения методики](REPORT.md).

## NOT VERIFIED / BLOCKED

Художественная приёмка и права на коммерческий выпуск AI-графики остаются за владельцем. Физические замеры и финальная читаемость отложены до Android RC. При сплошной застройке соседние башни частично перекрывают друг друга и Сердце, особенно на Мосту. В плотной группе на повороте сближаются полосы ОЗ. Камера, плотность волн, HUD и сетка оставлены штатными.
