# MAP.REWORK.2 · Миссии 5–7

[Сравнить с ползунком](index.html) · [Наблюдения и профиль](REPORT.md) · [Команды и XML](REPRODUCE.md) · [Исходники и промпты](../../../ArtSource/MountainIslands/README.md)

Откройте index.html локально. В парах слева показана база #197, справа — новая версия. Снимки Game View сделаны в Play Mode со штатным HUD. Пары ниже можно раскрыть. В галерее доступны оба исходных размера, 1600×720 и 1600×1000.

## 05 · Туманные террасы

![Террасы до и после](views/5-20x9-start.jpg)

[Эскиз и кадр](views/5-concept.jpg) · [Разметка](before/20x9/5/layout.svg) · [Обычная волна 3](after/5-regular.jpg) · [Подсказка](after/20x9/5/hint.jpg) · [Летуны](after/20x9/5/flight.jpg) · [Ворота и броня](views/5-gate.jpg) · [Край и павильон](views/5-edge.jpg) · [Бой](5.mp4)

## 06 · Лунные руины

![Руины до и после](views/6-20x9-start.jpg)

[Эскиз и кадр](views/6-concept.jpg) · [Разметка](before/20x9/6/layout.svg) · [Обычная волна 3](after/6-regular.jpg) · [Выход Стража](views/6-gate.jpg) · [Обгон](after/20x9/6/overtake.jpg) · [После Стража](after/20x9/6/warden-fell.jpg) · [Край и апсида](views/6-edge.jpg) · [Бой](6.mp4)

## 07 · Грозовой перевал

![Перевал до и после](views/7-20x9-start.jpg)

[Эскиз и кадр](views/7-concept.jpg) · [Разметка](before/20x9/7/layout.svg) · [Обычная волна 3](after/7-regular.jpg) · [Ворота](views/7-gate.jpg) · [Печать и Storm](after/20x9/7/wave216.jpg) · [Край и бастион](views/7-edge.jpg) · [Бой](7.mp4)

[Исправление после ревью, 20×9](views/7-review-20x9.jpg) · [16×10](views/7-review-16x10.jpg). В этих двух парах слева показан дефект первой версии PR, справа — исправленный проход по настилу.

## Одинаковые тики

| Миссия | Подготовка | Все клетки | Волна 6, тик 270 | Тот же тик ×2 | Оригиналы и CSV |
|---|---|---|---|---|---|
| 5 · 20x9 | [Пара](views/5-20x9-start.jpg) · [640](views/5-20x9-start-small.jpg) | [Пара](views/5-20x9-full.jpg) · [640](views/5-20x9-full-small.jpg) | [Пара](views/5-20x9-wave270.jpg) · [640](views/5-20x9-wave270-small.jpg) | [До](before/20x9/5/fast270.jpg) · [После](after/20x9/5/fast270.jpg) | [До](before/20x9/5) · [После](after/20x9/5) |
| 5 · 16x10 | [Пара](views/5-16x10-start.jpg) · [640](views/5-16x10-start-small.jpg) | [Пара](views/5-16x10-full.jpg) · [640](views/5-16x10-full-small.jpg) | [Пара](views/5-16x10-wave270.jpg) · [640](views/5-16x10-wave270-small.jpg) | [До](before/16x10/5/fast270.jpg) · [После](after/16x10/5/fast270.jpg) | [До](before/16x10/5) · [После](after/16x10/5) |
| 6 · 20x9 | [Пара](views/6-20x9-start.jpg) · [640](views/6-20x9-start-small.jpg) | [Пара](views/6-20x9-full.jpg) · [640](views/6-20x9-full-small.jpg) | [Пара](views/6-20x9-wave270.jpg) · [640](views/6-20x9-wave270-small.jpg) | [До](before/20x9/6/fast270.jpg) · [После](after/20x9/6/fast270.jpg) | [До](before/20x9/6) · [После](after/20x9/6) |
| 6 · 16x10 | [Пара](views/6-16x10-start.jpg) · [640](views/6-16x10-start-small.jpg) | [Пара](views/6-16x10-full.jpg) · [640](views/6-16x10-full-small.jpg) | [Пара](views/6-16x10-wave270.jpg) · [640](views/6-16x10-wave270-small.jpg) | [До](before/16x10/6/fast270.jpg) · [После](after/16x10/6/fast270.jpg) | [До](before/16x10/6) · [После](after/16x10/6) |
| 7 · 20x9 | [Пара](views/7-20x9-start.jpg) · [640](views/7-20x9-start-small.jpg) | [Пара](views/7-20x9-full.jpg) · [640](views/7-20x9-full-small.jpg) | [Пара](views/7-20x9-wave270.jpg) · [640](views/7-20x9-wave270-small.jpg) | [До](before/20x9/7/fast270.jpg) · [После](after/20x9/7/fast270.jpg) | [До](before/20x9/7) · [После](after/20x9/7) |
| 7 · 16x10 | [Пара](views/7-16x10-start.jpg) · [640](views/7-16x10-start-small.jpg) | [Пара](views/7-16x10-full.jpg) · [640](views/7-16x10-full-small.jpg) | [Пара](views/7-16x10-wave270.jpg) · [640](views/7-16x10-wave270-small.jpg) | [До](before/16x10/7/fast270.jpg) · [После](after/16x10/7/fast270.jpg) | [До](before/16x10/7) · [После](after/16x10/7) |

## VERIFIED

Полные EditMode 1685/1685 и графический PlayMode 321/321 прошли без пропусков. Сверены 76 из 76 циклов выбора, застройки и повторного выбора, проекции и 18 волн HYBRID.3. Минимум альфы опор 0,9804. Две пересборки совпали по 50 SHA-256. [Подробности проверки](REPRODUCE.md).

## NOT VERIFIED / BLOCKED

В Editor при первом входе в миссию 1 набор Battlefield вырос на 30,66 МиБ. [Память, прозрачность и плотные ОЗ](REPORT.md) требуют внимания на устройстве. Финальное художественное решение и проверка прав у владельца. TECNO Spark 40 и Honor Pad X8a остаются в ANDROID.CLOSED.RC.1 после MAP.REWORK.3.
