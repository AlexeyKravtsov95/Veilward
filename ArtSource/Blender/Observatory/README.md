# Исходники сферы и террасы «Обсерватории»

Оригинальные модели и компоновка атласов созданы Codex для VEILWARD 07.12.2026 по задаче #59. Редактируемые мастера — `Environment_ObservatoryArmillary.blend` и `Environment_ObservatoryTerrace.blend`. Сцены используют метры, применённые трансформации и один UV-атлас на объект. Начало координат сферы находится на уровне земли в центре основания. Центр настила привязан к прежней точке сборщика.

Зерно кисти обоих атласов получено из репозиторного `BroadFlagstoneRoad.jpg` через разность частотных полос. Авторство и статус этого мастера описаны в [provenance Battlefield](../../InkAndLanterns/Battlefield/PROVENANCE.md#исходные-мастера-artsourceinkandlanternsbattlefieldmasters). Форма швов, хроматика, градуировка и геометрия созданы для этой работы. Авторская компоновка сделана в сессии Codex (GPT-6) по заданию владельца. Референсы — игровые «Святилище» и «Мост», входной материал авторского скрипта — репозиторный мастер дороги. Параметр 5901 фиксирует вариации швов и мазков настила. Внешние ассеты не добавлялись. Исходники сохраняют ограничения общего проекта и исходного мастера. Коммерческое подтверждение мастера остаётся за владельцем.

## Правка и экспорт

Править геометрию в `.blend`. Для правки окраски редактировать `paint_observatory.py` и запустить его из корня проекта через Python 3 с Pillow. Текстуры подключены в Blender по относительным путям. `observatory_models.py` без флага `--export` регенерирует оба исходных мастера и используется только для воспроизведения исходной авторской геометрии.

```bash
blender_exec=/Applications/Blender.app/Contents/MacOS/Blender
source_dir=ArtSource/Blender/Observatory
python3 "$source_dir/paint_observatory.py"
for part in Armillary Terrace; do
  "$blender_exec" -b "$source_dir/Environment_Observatory$part.blend" \
    --python-exit-code 1 --python "$source_dir/observatory_models.py" -- --export
done
```

Экспорт объединяет детали в памяти и записывает один FBX на ассет в `Assets/_Game/Art/Models/Battlefield`. Осевой пресет ART.4 переводит исходник в Unity Y-up с масштабом 1. `VEILWARD → Rebuild Observatory Mission` импортирует геометрию с normals из FBX, без коллайдеров, и назначает локальные URP/Unlit материалы с BaseColor и ASTC 6×6 для мобильных платформ.

| Ассет | Треугольники | Материалы | BaseColor |
| --- | ---: | ---: | --- |
| Сфера | 4 944 | 1 | 512×512 |
| Терраса | 60 | 1 | 1024×512 |
