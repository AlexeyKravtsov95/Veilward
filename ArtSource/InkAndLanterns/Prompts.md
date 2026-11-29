# Авторинг Ink and Lanterns

Мастера получены 25.11.2026 во встроенном OpenAI ImageGen с параметром прозрачного фона. Модель, версия и seed инструментом не раскрыты. Вход для каждого запроса — утверждённый владельцем лист из `ArtSource/References/ART_REWORK_0`, blob `bca4ed2d46e325b65a7ee9f580322ee4da2a269b`. Оригинальные RGBA-выходы сохранены в `Masters/`. Подготовка слоёв и кадров автоматизирована в `prepare_sprites.py`. Подтверждение коммерческого использования остаётся за владельцем. [Решение владельца по референсу](https://github.com/AlexeyKravtsov95/Veilward/issues/100) · [Условия OpenAI](https://openai.com/policies/terms-of-use/).

## Первая серия. Общая часть

> Create a production game sprite master for VEILWARD. The attached approved Ink and Lanterns concept sheet is a STYLE and DESIGN reference. Use expressive textured ink outlines, matte gouache and hand-painted brushwork, indigo/jade shadows, warm strong coral and yellow-gold. Prioritize a bold silhouette with thick dark ink and large clear facial features that survive at 45–90 pixels. Orthographic 3/4 view at 28 degrees above ground level. Isolated art, actual transparent RGBA background, no paper texture outside objects, no cast shadow, detached debris, headings, text, border, grid lines or stage. Center each object with generous transparent outside margin.

### Flame1

> One compact ember lantern shrine, use L1 at lower left of the reference. Render EXACTLY TWO ISOLATED CUTOUTS side-by-side on the canvas, one in each half, no contact. LEFT half: the full compact shrine by itself, flat visible ink stone footing, one rectangular amber paper lantern with luminous broad golden panes and short teal roof with upward tips, a hand-tied rope around the low dark rock pedestal. The top of its roof is a perch. RIGHT half: one seated white fox spirit facing screen-right, white face with black eye and cheek ink, coral ear tips, a single broad coral flame tail curled left, paws together, full head and body, entirely separate from shrine. Similar painted look and contrasts to the reference.

### Flame2

> An intermediate ember lantern tower between L1 and L3 of the reference. Render EXACTLY TWO ISOLATED CUTOUTS side-by-side on the canvas, one in each half, no contact. LEFT half: shrine by itself, two wide gold paper lantern panels side by side and one short suspended coral charm on either side, deep jade broad bow-roof with a second small raised center ridge and warm bronze trim, open wooden frame around amber windows, two-layer ink stone pedestal tied with knotted rope. Strong wider silhouette with central roof perch. RIGHT half: one seated white fox spirit facing screen-right with two sweeping distinct coral and gold flame-shaped tails extending left, alert black eye, coral cheek ink and ears, paws together, full head and body, fully separate from the shrine. Draw at game-asset scale with a simple ink contour.

### Flame3

> A large three-bay shrine and multi-tailed ember spirit based on L3 at the lower left of the reference sheet. Render EXACTLY TWO ISOLATED CUTOUTS side-by-side on the canvas, one in each half, no contact. LEFT half: shrine by itself, ornate high stepped slate pedestal with tall squared pilasters, three broad illuminated amber windows, flared double indigo/jade roof profile with copper-gold roof crest, two dangling vermilion lanterns, white folded offerings tied to ritual rope, wide solid visible footing. Top roof ridge supports a fox spirit. RIGHT half: one powerful seated ivory fox spirit facing screen-right with three big distinct curling coral-and-gold flame tails to the left, bold pointy ears, keen dark eye, gold ear clasp and a broad coral marking. Full figure, no overlap with the shrine. Confident ink wash and high contrast.

### Warden

> One complete Rift Warden character based on the approved bottom-right ref. Independent stout intimidating silhouette with long sharp ivory and coral fox-style ceremonial mask, two pointed horns, dark eye sockets and golden eyes, broad ivory ash mane, a single large asymmetric antique-gold shoulder pauldron, overlapping deep indigo pleated robes with printed jade trims and coral cords, heavy boots planted in a broad stride. Left of its silhouette an oversized brass ritual bell with visible mouth and coral tassel held out on wrapped short crook, right shoulder the gold pauldron. Pose is oriented slightly screen-right. Paint deliberately broad shapes with inky borders, dark outlines and ochre gold. One single isolated full-body cutout, no other figures, no supporting objects, transparent beneath boots.

## Повторная серия. Общая часть

> Use the approved Ink and Lanterns concept sheet as design and visual style reference for production raster game art. Clear, bold ink contours, restrained textured gouache, shadows in deep indigo and jade, bright cream and vermilion and warm gold. Make the silhouette and face legible at 60 pixels high. Actual alpha cutout on transparent RGBA, no backdrop, text, border, shadow, spark or detached pieces. Entire bodies are visible.

### Shade

> Draw the paper and ink Shade spirit seen in the lower central panel. A large ivory angular paper cat/fox mask with one big orange eye visible in sharp three-quarter view toward screen-right, thick coral brush stroke on the brow, an impish angled mouth, wicked dark claw extended forward, compact swinging angular paper robe in ink purple, cream hem and V-shaped red ribbons that trail behind. Small separated legs bent in a confident running step. Strong black ink, tactile paint. One single centered character cutout, with extra room on all sides, suitable for a 2.5D orthographic mobile game.


## Сохранённые выходы

| Мастер | Идентификатор файла ImageGen |
| --- | --- |
| Flame1 | exec-0d81cb3e-d3d7-4833-94a5-511410b1cb93.png |
| Flame2 | exec-1478bbad-ff4a-411e-b6e6-5a4b8859e3a2.png |
| Flame3 | exec-308677eb-3d03-4255-ab93-a44e09e8ceec.png |
| Shade | exec-f2d87f33-bbc3-4bdf-a327-24c15d5e4692.png |
| Warden | exec-150dfde9-b293-47b4-a676-56345ac3d2a6.png |

Первый запрос Shade завершился сетевой ошибкой. Для сохранённого Shade использован повторный запрос выше. Для L3 задана маска по краю конька, чтобы в игре остался отдельный лис с правой половины мастера. Ручная дорисовка в процессе подготовки не выполнялась.

## Серия TIDE L1–L3 (ART.REWORK.1a / #109)

Мастера получены 29.11.2026 встроенным инструментом генерации изображений (`image-generator` / `generate_image`) в формате JPEG на сплошном белом фоне `#FFFFFF`. Модель, версия и seed инструментом не раскрыты. Входные референсы для каждого запроса: утверждённый владельцем лист `ArtSource/References/ART_REWORK_0/ink-and-lanterns-concept.png` (blob `bca4ed2d46e325b65a7ee9f580322ee4da2a269b`) и соответствующий мастер `ArtSource/InkAndLanterns/Masters/Flame{1,2,3}.png` для согласования толщины тушевых контуров, кисти, ракурса 28° и контраста. Исходные файлы сохранены без перекодирования в `ArtSource/InkAndLanterns/Masters/Tide{1,2,3}.jpg`. Извлечение трёх независимых RGBA-слоёв (`Shrine`, `Bell`, `Spirit`), удаление белого фона (внешний flood-fill и внутренние просветы ≥ 140 px с деконтаминацией края), горизонтальное отражение `Tide3Spirit` для единого направления взгляда вправо и регистрация на холсты (`384 px` для Shrine/Spirit, `256 px` для Bell) автоматизированы в `prepare_sprites.py`. Ручная дорисовка не выполнялась. Правовая проверка и подтверждение коммерческого использования остаются за владельцем проекта (см. `Docs/ART_PIPELINE.md`).

### Tide1

> Generate a wide 16:9 production game sprite master sheet for VEILWARD Tower Defense, matching the exact hand-painted "Ink and Lanterns" visual style of ink-and-lanterns-concept.png and Flame1.png. SUBJECT: TIDE Level 1 ("Tide Bell" / Колокол прилива) — an expressive water spirit keeper and a compact tidal bell shrine. NOT a fox, NOT a recolored FLAME shrine. Palette: deep indigo and slate-blue ink shadows, rich jade-teal temple tiles and robes, glowing luminous aqua-cyan water highlights, pale moonlit-ivory spirit face, restrained antique bronze and muted gold. Render EXACTLY THREE COMPLETELY SEPARATED, ISOLATED CUTOUTS side-by-side on pure solid white (#FFFFFF), thick closed dark-ink outer contours, no shadows/text/labels. LEFT: Tide1 Shrine (empty belfry arch, NO bell inside) — compact low dark-slate circular water basin with glowing aqua swirling water, two short indigo-wood posts supporting a simple curved jade-teal tiled belfry arch roof. MIDDLE: Tide1 Bell — compact dome-shaped antique bronze tide bell with rounded bronze top hanging loop, teal-patina wave embossing, glowing aqua inner rim. RIGHT: Tide1 Spirit — compact young water spirit standing in 3/4 view facing screen-right, pale moonlit-ivory face, big dark-ink eyes with aqua glint, short indigo-teal hair with turquoise fin-ears, short indigo-jade tunic with bronze-gold cord, single curling aqua water-ribbon, holding a short wooden-and-bronze bell striker mallet.

### Tide2

> Wide 16:9 "Ink and Lanterns" TIDE Level 2 master sprite sheet matching ink-and-lanterns-concept.png and Flame2.png, three isolated thick-ink-outlined cutouts on solid #FFFFFF. LEFT: Tide2 Shrine (NO bell inside) — wider two-stepped dark-slate stone basin flanked on left and right by carved stone water-spouts pouring glowing aqua streams, two indigo-and-bronze pillars supporting a broad flared double-eave jade-teal wave-roof with bronze tips and hanging indigo wave-talisman pennants. MIDDLE: Tide2 Bell — larger broader fluted antique-bronze and jade-patina ritual tide bell with scalloped lower rim, raised bronze wave-scroll reliefs, glowing aqua accents, twin-ringed bronze crown suspension loop. RIGHT: Tide2 Spirit — upgraded robed water spirit keeper facing screen-right, turquoise fin-ears, curved jade-and-gold crescent headband, wide-sleeved layered indigo-and-jade haori with warm gold clasp, two sweeping luminous aqua water-ribbons, ornate bronze-ringed chime striker staff.

### Tide3

> Wide 16:9 "Ink and Lanterns" TIDE Level 3 master sprite sheet matching ink-and-lanterns-concept.png and Flame3.png, three isolated thick-ink-outlined cutouts on solid #FFFFFF. LEFT: Tide3 Shrine (NO bell inside) — grand wide terraced dark-slate tidal sanctuary with broad glowing aqua pools and twin cascading side waterfalls, ornate bronze-trimmed pillars, sweeping indigo-and-jade pagoda belfry roof with two dangling turquoise-and-gold water lanterns, crowned on top by a huge open arching cresting sea-wave / twin curved turquoise tide-horns framing a glowing gold tide emblem. MIDDLE: Tide3 Bell — grand imperial antique-bronze and warm-gold ceremonial Tide Bell with ornate dragon-wave crown loop, bold glowing aqua-turquoise tide-seal inlay, sculpted scalloped golden rim, knotted warm-gold and coral ritual cord tassel. RIGHT: Tide3 Spirit — majestic ceremonial water spirit guardian, twin-horned cresting wave crown, sweeping layered indigo/jade/gold ceremonial mantle, radiant arching aqua tide-halo and swirling water ribbons, gilded ceremonial bell-scepter with glowing aqua droplet tip.

### Сохранённые выходы TIDE

| Мастер | Исходный файл генератора | SHA-256 |
| --- | --- | --- |
| Tide1 | `tide1_1795944895431.jpg` | `d7b0a7f1fb0dbf9d159851a29125a3b8c4a1f7e09444b74f50a897234059eec5` |
| Tide2 | `tide2_v3_1795944966775.jpg` | `f0e375a264d08a25567307a6cb5bb4cc47f4263830e5f45c6fb9a7cf9d3c94c1` |
| Tide3 | `tide3_v2_1795944958252.jpg` | `16197e375008e2e6dd26727b7874cc0b7d544cc6762bd6fa53df47605c4ffd2e` |
