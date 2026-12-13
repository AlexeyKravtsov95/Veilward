# HYBRID.2 · Источники Ink

14.12.2026. Два оригинальных мастер-листа созданы для VEILWARD встроенным генератором изображений OpenAI в Codex. Запрошен прозрачный фон. Версия модели, seed и отдельный job ID не предоставлены. Идентификаторы выходных файлов приведены ниже. Вход — предоставленный владельцем проекта Wildfire_reference.png из Veilward_HYBRID_2_Agent_Kit.zip, использованный как художественный ориентир по прямому заданию. В сборку референс не включён. Сторонних наборов и новых зависимостей нет. Право использовать референс для этой задачи следует из поручения владельца. Отдельное подтверждение прав на распространение, условий сервиса и коммерческого использования владельцем остаётся открытым до выпуска.

## Wildfire · exec-7510479f-e3d4-4101-905c-b366e21e7822

[Мастер](Masters/Wildfire.png)

> Create a single production sprite atlas on a transparent background. Landscape 3:2 aspect ratio. EXACTLY six isolated sprites, in a precise evenly spaced 3 columns x 2 rows grid with equal square cells, each sprite centered, generous empty transparent gutters both ways, do not overlap. No text, borders, ground, UI, shadow or background. Use the uploaded game mockup only as artistic reference for the ink outlines, chiseled brushwork, color and detail of the bottom-right spirit and shrine. Top row = THREE spirits floating alone with no tower or architecture, left to right levels 1, 2, 3. Bottom row = THREE matching architectural lantern shrines alone, left to right levels 1, 2, 3, each seen from a slightly elevated isometric front angle, squat and readable, no spirits. Spirits and shrines will be stacked in the game engine. Beautiful high-end Japanese fantasy painted cel shading, dark indigo ink contour, broad clean shapes, legible at 100px. Wildfire, a serpentine Eastern fire dragon facing RIGHT in an S-shaped elegant curve as in the mockup, vermilion and gold scales, amber belly, ivory flame-like mane, teal wind ribbons and a few tiny gold sparks. L1 playful young coiled dragon with two tiny horns, L2 mature longer fiery dragon with sweeping mane, L3 majestic blazing crowned dragon with branching antlers and double spiral of winds. Lower row develops from a single lit amber hexagonal lantern with black pagoda roof to a tall double-roof lantern with gold tips to an ornate gilded triple-tier shrine with side lanterns, warm orange light shining from within. No lettering.

## Magma · exec-b0466cd5-88d3-4dc4-bf4e-d5be1f9e1ee8

[Мастер](Masters/Magma.png)

> Create a single production sprite atlas on a transparent background. Landscape 3:2 aspect ratio. EXACTLY six isolated sprites, in a precise evenly spaced 3 columns x 2 rows grid with equal square cells, each sprite centered, generous empty transparent gutters both ways, do not overlap. No text, borders, ground, UI, shadow or background. Use the uploaded game mockup only as artistic reference for the ink outlines, chiseled brushwork, color and detail of the bottom-right spirit and shrine. Top row = THREE spirits floating alone with no tower or architecture, left to right levels 1, 2, 3. Bottom row = THREE matching architectural lantern shrines alone, left to right levels 1, 2, 3, each seen from a slightly elevated isometric front angle, squat and readable, no spirits. Spirits and shrines will be stacked in the game engine. Beautiful high-end Japanese fantasy painted cel shading, dark indigo ink contour, broad clean shapes, legible at 100px. Magma, a stocky and powerful black VOLCANIC STONE GUARDIAN spirit, broad blocky shoulders, fists, a horned stone mask with bright yellow eyes, cracked glowing molten orange seams, restrained golden shimenawa sacred ropes, tiny lava sparks, facing the viewer and slightly to the right, emerges as a bust above the ground. L1 compact chunky cub with rounded boulder shoulders, L2 larger guardian with two horns and one raised fist, L3 colossal crowned guardian with jagged basalt spires, huge symmetrical pauldrons and golden sun crest. Clearly increasing silhouette. Bottom row is three independent lit squat volcanic stone shrine structures designed to place underneath the spirits. L1 low hexagonal charcoal stone brazier full of glowing magma, L2 stepped dark carved basalt altar with lava pouring from its basin, L3 wide three-spout carved gold trimmed black temple forge with flowing lava. No characters in bottom row. Truly transparent empty space without glow haze around the cutouts.

## Пересборка

Границы колонок каждого листа и разделение на дух и постройку зафиксированы в prepare_sprites.py. Применяется штатная регистрация Ink, высота 384, без ручной перерисовки. Расположение слоёв, размеры и точки Muzzle настроены в InkBattleArtBuilder. Сохранены общий камень, материал Shrine, исходный шейдер и параметры мобильного импорта. Только игровые PNG и префабы находятся в Assets.

```bash
python3 -B ArtSource/InkAndLanterns/prepare_sprites.py --family hybrids
python3 -B ArtSource/InkAndLanterns/prepare_sprites.py --family hybrids --check
python3 -B ArtSource/InkAndLanterns/prepare_sprites.py --family hybrids --check-hashes
```

В Unity выполнить VEILWARD → Ink and Lanterns → Import and bind Wildfire and Magma. Проверить, что при сохранении Battle нет посторонних изменений порядка сериализованных объектов. [Прогоны и ограничения](../../Docs/review/HYBRID.2/README.md).
