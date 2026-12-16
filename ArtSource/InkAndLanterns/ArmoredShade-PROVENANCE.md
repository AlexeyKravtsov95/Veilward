# Происхождение бронированной Тени

Актуальные контуры, происхождение и сборка описаны в [ENEMY.REWORK.1](Procession.md). Ниже сохранена история предыдущего рисунка на ревизии `7ff55c45`.

Исходник создан 05.12.2026 в OpenAI Codex (GPT-6) для VEILWARD по заданию владельца. [Редактируемый рисунок](render_armored_shade.py) задаёт контуры, заливки, положения ног и одинаковое зерно на трёх кадрах. Seed зерна — `2471`. Использована программная растеризация через Pillow 12.3.0.

Входные материалы — описание новой Тени из задания и визуальный контекст существующих Тени и Стража из VEILWARD. Скрипт рисует на прозрачном холсте только из координат и цветов в исходнике. Он не загружает изображения, шрифты или ресурсы. Сторонних условий лицензирования и распространения изображений в составе этого вклада нет. Приёмка владельцем и решение о дальнейшем распространении относятся к review и выпуску проекта.

Выходные файлы — `ArmoredShadeStride0.png`, `ArmoredShadeStride1.png` и `ArmoredShadeStride2.png` в `Assets/_Game/Art/Sprites/InkAndLanterns/`. Префаб `ArmoredShade.prefab` использует общие материалы Spirit и SpiritOccluded и существующую структуру префаба обычной Тени.

Воспроизведение из корня репозитория

```bash
shade_frames="$(mktemp -d)"
python3 ArtSource/InkAndLanterns/render_armored_shade.py "$shade_frames"
for frame in 0 1 2; do
  cmp "$shade_frames/ArmoredShadeStride$frame.png" \
      "Assets/_Game/Art/Sprites/InkAndLanterns/ArmoredShadeStride$frame.png" || exit 1
done
```
