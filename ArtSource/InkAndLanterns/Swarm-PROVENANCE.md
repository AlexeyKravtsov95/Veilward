# Происхождение духа Роя

Оригинальный рисунок создан в OpenAI Codex (GPT-6) для VEILWARD 09.12.2026 по задаче владельца. Редактируемый исходник — [render_swarm.py](render_swarm.py). Он задаёт контуры плаща, согнутых лап и маски, три позы шага и зерно с seed 6105. Скрипт растеризует контуры через Pillow 12.3.0. Входы — описание Роя из GDD и визуальный контекст существующих Теней проекта. Скрипт рисует из координат и цветов, без внешних изображений, шрифтов и моделей. Для этого вклада сторонних условий лицензирования нет. Приёмка владельцем открыта.

Три PNG по 192×192 импортируются как Single Sprite с pivot у основания. Префаб использует общие материалы Spirit и SpiritOccluded, существующую анимацию бумажного силуэта и компактную полоску ОЗ. Геометрия — два спрайтовых квадрата, включая существующий проход для окклюзии. 3D-источник и FBX к этому 2D-ассету неприменимы.

```bash
swarm_frames="$(mktemp -d)"
python3 ArtSource/InkAndLanterns/render_swarm.py "$swarm_frames"
for frame in 0 1 2; do
  cmp "$swarm_frames/SwarmStride$frame.png" \
      "Assets/_Game/Art/Sprites/InkAndLanterns/SwarmStride$frame.png" || exit 1
done
```

Команда Unity **VEILWARD → Ink and Lanterns → Import and bind Swarm** выставляет настройки импорта, собирает префаб и обновляет ссылку в Battle. Метаданные сохранены из Unity.
