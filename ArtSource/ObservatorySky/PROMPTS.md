# Обсерватория · запросы для слоёв окружения

В порядке получения исходников. 01 — [утверждённая подготовка](../../Docs/VisualReferences/Observatory/01-observatory-preparation.png), Spawn* — спрайты Veilward из `Assets/_Game/Art/Sprites/Battlefield`. Имена exec-* идентифицируют локальные выдачи инструмента. Промежуточные варианты приведены для истории правок, для сборки достаточно финальных PNG. Повторный запуск генерации не гарантирует идентичный рисунок.

## island

Вход — 01. Файл `exec-3648fdc8-0912-48a7-837f-f342eab6d287.png` — промежуточный вариант.

```text
Use case: precise-object-edit. Image 1 is my approved Veilward map concept and edit target. Produce the isolated floating island terrain sprite ONLY, transparent background, wide 16:9 canvas, high resolution. Exactly preserve the silhouette, view, proportions, composition, painterly anime detail and palette of the original floating island. Preserve the exquisite twisted blue pine with visible roots and brass telescope on its tiny viewing terrace at upper left, arcaded white marble railings, broken columns with gold highlights, navy star banners, blue hydrangeas, white lilies, clumps of rocks and ivy, star flecks, the entire grass rim and imposing detailed indigo rock escarpment with embedded gilded ruined arches and the narrow bright blue waterfall slightly right of center at the front. Preserve the original thin shadows and cool varied teal green flecked mossy grass. Precisely REMOVE ALL of the following from the illustration and replace with matching continuous quiet grass: the ENTIRE looping stone road, ALL its curbs, the central terrace with its star design, the red gate and purple portal and lanterns, the large circular observatory with its stairs, crystal and armillary sphere at the upper right. No paths or patterns whatsoever. Keep a flat empty grassy meadow covering the whole interior including the vacated top right and lower left. Keep decorations tight to OUTER EDGES only. Remove ALL sky, background, clouds and distant objects. Alpha outside the island. Fully visible uncropped island with very little padding all around. No characters, text, letters, grid, border, UI, shadows on backdrop or added structures.
```

## garden

Вход — island. Файл `exec-3170f648-b38e-40fb-a8ea-422820f5ca50.png` → `ObservatoryIsland.png`.

```text
Precise-object-edit. This is my painted 2.5D terrain sprite with transparent background. Change ONLY two areas while otherwise preserving this exact artwork, same original framing and canvas ratio and alpha, identical edge detail. (1) Move the small group of broken white columns just to the right of center on the FAR edge of the meadow to slightly further LEFT (about 9% of the image width), exactly centered at 56% of the image width, while making them a little shorter. Fill the space where they were with uninterrupted teal grass. The grass edge at this location needs to stay high, leaving room for construction. Maintain the density of tiny flowers, ivy, blue hydrangeas and broken columns and their cast shadows. (2) Thin the yellow grass flecks in the center of the meadow just a little so the ground is a little more quiet, same hand painted blue-green mottled grassy base, with tiny white starlike flowers near the perimeter. Keep the beautiful twisted pine, telescope and their bases, arches under the front, narrow waterfall, stars and other accents. Do NOT add any structures, paths, characters, sky, background, or other objects. Sharp hand painted anime brushwork with luminous twilight. No crop.
```

## sky

Вход — 01. Файл `exec-4bc68d43-8525-44a5-ab32-6a48eda4074d.png` — промежуточный вариант.

```text
Use case: precise-object-edit. My approved artwork is the edit target. Produce the BACKGROUND sky layer ONLY of this hand-painted fantasy game world, to go behind the floating island. Very wide landscape 2.2:1 frame. Erase the entire foreground grassy island, the pine, all foreground objects, rocks, road, observatory, waterfall and gate. Fill behind with the exact same vivid dreamy deep blue twilight vista as around the original edges. A seamless sea of voluminous luminous periwinkle, lavender and deep cobalt clouds, atmospheric perspective, soft peach-tipped edges in the upper left and lower corners, tiny faint white diamond stars high in the indigo sky. A couple of very tiny faraway floating Japanese mountain shrines with warm pinpricks of light and waterfalls tucked in the cloud wisps near the far upper left and upper right. No large central objects, no moon, no hard outlines. Preserve soft painterly fine cel anime brushwork with depth, lighter in the upper left, strong cool blues along bottom edge. No text, interface, characters, framing or ground. Full bleed landscape background.
```

## dusk

Вход — sky + 01. Файл `exec-4da0446b-6577-430a-90a8-f4972e6e6869.png` → `ObservatorySky.png`.

```text
Image 1 is my Veilward backdrop sky layer to edit. Image 2 is my approved Veilward reference screenshot concept, only for the mood, twilight, cloud style, floating shrines and color palette of its sky. Output ONLY a full bleed sky backdrop bitmap, very wide landscape 2.2:1, no foreground elements, no ground, no UI. This will be cropped on each side and most of the centre covered. Make twilight darker, more navy and painterly, silvery starlit late dusk as in image 2 with rich deep ink blue upper sky speckled with tiny crisp white diamond stars, detailed periwinkle cumulus with warm dusk pink-orange edges and a softer sea of cool luminous blue clouds in the lower half. Keep the middle very quiet. Key edit: move the two floating tiny faraway Japanese pagoda villages from the extreme edges so ONE ethereal floating mountain shrine with an indigo silhouette, warm gold lit windows and thin waterfalls into mist is located at 44 percent from the left (just left of center), its peak at 19 percent from the TOP. Peak should be about 6% of image width, delicate, faded in blue. Place the other similar floating shrine much further LEFT at 19 percent from the LEFT, peak at 21 percent from TOP. The right should have only deep midnight blue, stars and fluffy dusk clouds. No large central object, no moon, no hard outlines, characters, trees or framing. No grassy island, no foreground plateau, no road, no gate, no observatory. Only a vast luminous deep blue fantasy sky.
```

## terrace

Вход — 01. Файл `exec-7a2dc10c-0173-4264-b36d-ca9c1bacdba8.png` — промежуточный вариант.

```text
Use case: background-extraction. Extract and redraw ONLY the flush marble star terrace in the CENTER of my Veilward painting, as a single flat 2D ground decal. Landscape canvas. Top-down plan, horizontal long axis, exactly overhead with NO perspective. Wide oblong shape, width to height ratio 2.45:1, long straight top and bottom and delicately scalloped rounded ends, pale lavender grey blue large marble flagstones, fine subtly worn diagonal seams and a thread-thin brass stone edging with tiny inset gold rivets. Recreate the subtle quiet brass inlay from the reference: one small sharp 8 pointed brass star at the center, two much smaller stars at the left and right ends, three thin intersecting eccentric elliptical orbital hairlines. Quiet flat garden pavement. Preserve the hand painted cel anime painted stone highlights and cool creamy blue lilac palette, matte flat low contrast. No lighting effects or glow, no shadow, no raised edge, no dark rim, no hole, no extra motifs, no grass, no letters or numbers, no lettering or UI. Use all the width of the canvas with minimal padding and a transparent background. No other objects whatsoever.
```

## brass

Вход — terrace. Файл `exec-fdc00237-47ff-489d-91a8-13d71cdc00c8.png` → `ObservatoryInlay.png`.

```text
Precise-object-edit. My Veilward flat pavement decal is the edit target. Preserve the EXACT silhouette, transparency, crop, flat pale lilac marble, pattern placement and same view as provided. For use at small size in the game: thicken all brass orbital inlay lines and the brass border around the marble to about 5-6 pixels thick at source resolution and darken their golden outlines slightly to make them crisp when zoomed out. Make the beveled seams of the large marble flagstones more clearly visible, use cooler lilac gray shadows. Enlarge the center eight-pointed gold star to 140 percent size. Preserve the flat delicacy of the design, do not add more rings, new details or other objects. Transparent background.
```

## east

Вход — 01. Файл `exec-af0d8402-49ca-4ce5-ae3d-4fcc6aba4bd5.png` — промежуточный вариант.

```text
Use case: background-extraction. Edit target is my own approved Veilward painting. Enlarge and extract ONLY the ROUND OBSERVATORY in the upper-right, isolated on transparent background. Preserve EXACT orientation, shape, viewing angle, palette, materials and stair arrangement of that building, in particular the straight flight of stairs on the LEFT must lead directly to the LEFT along the road, facing WEST, viewed from the SIDE. NO stairs facing the camera. The roof and foundation are wide shallow horizontal ellipses, round white marble classical colonnade seen from a slightly elevated orthographic 3/4 game camera. Arched doorway on LEFT quarter of building facing LEFT, dark open interior, warm glow at threshold. Remove ONLY the glass turquoise crystal to leave the door empty for a dynamic in-game crystal. Preserve the two warm glowing tall amber arched windows on the right, marble columns, rich navy roof trim with tiny gold stars, shallow round foundation projecting to right, short run of stairs projecting to the LEFT with low stone balustrades, and single bright gilded armillary sphere with thin rings holding a small glowing gold sun crowning the rotunda. Keep right hand dark blue star banner on a pole mounted on foundation. No additional elements. Faithful detailed hand-painted anime style as reference, subtle painted outlines, cool indigo ambient shadows and warm glints. Square canvas close up tight framing with whole sprite visible including roof and stair. No grass, road, sky, ground, UI, text, characters or other objects.
```

## high

Вход — east + 01. Файл `exec-f82be1e7-316d-47ce-9121-edc684feb60a.png` — промежуточный вариант.

```text
Use case: precise-object-edit. Image 1 is the target, a game sprite of a round observatory. Image 2 is the desired overall framing reference for the camera, in particular the observatory in the upper right. RE-RENDER IMAGE 1 AT A DIFFERENT CAMERA ANGLE. Move the camera HIGHER above the structure to see it from about 38 degrees elevation looking DOWN at it. Orbit around it to the right by 45 degrees so the stairs stick out from the LEFT edge of the oval base and the entrance is seen at a sharp angle on the left. The armillary sphere on the roof should be seen from above too. The door faces to our LEFT not towards us. The top plane of the shallow circular stone foundation and the top of the roof are visible. A short set of FOUR straight steps travels up FROM THE LEFT EDGE HORIZONTALLY TO THE RIGHT, to the entrance. Double stone rails on both sides. The bottom step is a near-vertical line down and to the right. Make sure door is open, dark and empty for a dynamic in-game jewel. Same gold sun in a single finely crafted golden ring sphere, same dark navy trim, white fluted pillars and warm arched windows on the right half and single navy gold-star pennant on right. 2.5D asset, detailed orthographic isometric game art. Isolate whole building on transparent background with no ground, grass, road, sky or other objects. Use the whole square image, little padding.
```

## turn

Вход — high. Файл `exec-06649c61-26a4-4245-9fa7-0c3af92e2d48.png` — промежуточный вариант.

```text
Edit this Veilward sprite by rotating the whole structure CLOCKWISE as seen from overhead, around its vertical axis, by another 35 degrees. Most important: the stairs must now project straight out to the LEFT instead of towards the foreground! The doorway is at 8 o'clock instead of 7 o'clock on the cylinder. Steps must be seen very much more from the SIDE, their outer edge slanting almost vertically down the image. Shorten the stairs slightly, 3 shallow steps, with golden-tipped railings. Keep the dark empty entrance, make it large enough for a crystal later, remove any obstacle in front of it. Show one extra window. Keep the beautifully drawn roof, golden orb with the rings, round creamy marble foundation, columns and windows and star pennant of original artwork. Reduce vertical viewing angle to 28 degrees elevation so it is easier to see the door. Keep cutout, transparent background, no road no ground or other objects. Precisely inked anime fantasy orthographic game asset.
```

## steps

Вход — turn. Файл `exec-6ff567a8-634f-4537-94a2-d74e239e2cdb.png` → `ObservatoryRotunda.png`.

```text
Adjust ONLY the tiny staircase on the lower LEFT of this existing transparent game sprite for use with a wide road. Make its opening about TWICE AS WIDE. Move the leftmost golden-topped newel post UP about 140 pixels so it sits at about 54 percent from the top of the canvas on the left edge, extend steps and rail upward to meet that post. Move the near post slightly downward. The straight flight of steps is heading west, almost directly to the left. The steps at the bottom of the flight must be nearly vertical lines in the image. Keep the same overall camera angle and proportions, amber windows, dark empty open doorway and roof armillary, single right-hand blue banner. Keep a subtly shaded dark indigo shadow inside the door so it is clearly visible. No lighting effects in the doorway. Do NOT add gate, grass, other landmarks, sky, road or ground. Transparent background.
```

## gateBack

Вход — SpawnToriiBack + 01. Файл `exec-d058c451-a829-4210-8508-40ba713614bd.png` → `ObservatoryToriiBack.png`.

```text
Image 1 is the edit target, an independent transparent rear layer of our Veilward portal game sprite. Image 2 is the artistic reference with the finished gate visible at lower left. Repaint ONLY the existing opaque pixels of image 1 to match the luminous red lacquer, purple slate roof with fine blue ridge highlights, warm bright golden lit lantern and gilt trim of the red gate in image 2. Saturated glowing cinnabar red. Keep shadow contrast. The exact same camera, silhouette, geometry, DIAGONAL angle, proportions, entire canvas, crop, alpha mask, location of the post, lantern, rooftop edge and rope are required for use in the game engine. This is intentionally a PARTIAL sprite; it has only one left rear post and one hanging lantern on the left. Do NOT add the missing right pillar, it is another layer. Keep right post and area between posts completely transparent as in input. No background, portal, ground, road, sky or glow outside the lantern.
```

## gateFront

Вход — SpawnToriiFront + gateBack. Файл `exec-3ac0acf5-7916-477f-9bf7-120a42ede341.png` → `ObservatoryToriiFront.png`.

```text
Image 1 is the edit target, an independent transparent right-front single post layer of our Veilward portal game sprite. Image 2 is a COLOR AND STYLE REFERENCE ONLY, the corresponding left-back layer. Repaint ONLY the existing opaque pixels of image 1 to match the luminous red lacquer, purple slate foot with fine blue highlights, glowing warm bright golden lit lantern and gilt trim of the red gate in image 2. Saturated glowing cinnabar red. Keep shadow contrast. The exact same camera, silhouette, geometry, proportions, entire canvas, crop, alpha mask, location of the post, lantern and crossbar as in image 1 are required for use in the game engine. A single right post, with exactly one hanging lantern at the right side. Keep the existing EMPTY SPACE above the post and on either side the same as in image 1. This is intentionally a PARTIAL sprite. No roof, no ropes, no left pillar, no background, no extension, no ground, no road, no sky or glow outside the lantern.
```

## veil

Вход — SpawnPortalVeil + 01. Файл `exec-c0050263-5110-4089-8f81-eb4f2dcb439c.png` → `ObservatoryVeil.png`.

```text
Precise edit. Image 1 is my transparent magical veil overlay in an original game. Edit ONLY the existing opaque portion in place. Image 2 is the artistic reference for the brilliant violet portal in its lower left red gate. Enhance the painted dark purple veil in image 1 with streaks of brilliant lavender magical flame, a handful of tiny white stars and deep violet streaks, and a brighter glowing lower edge. Keep EXACTLY the same alpha silhouette, scale, placement, slanted angles and size of whole canvas, including transparent margin. The shape occupies just a tiny sliver less than one sixth of the width, centered horizontally and mostly in the bottom half. Do not draw any part of the gate, wood, lanterns or any other object. Only this small oblique vertical sliver of deep purple portal, NO additional forms, no background. Keep transparency.
```

## Коррекция по замечаниям владельца, 12.12.2026

Для следующих пяти запросов использованы предыдущие четыре спрайта из [первой версии PR](https://github.com/AlexeyKravtsov95/Veilward/tree/9b113dd3eda068dd565701a3a8e4a2a5246059f7/Assets/_Game/Art/Sprites/Battlefield) и крупные планы. 01 — подготовка, 02 — [пятая волна](../../Docs/VisualReferences/Observatory/02-observatory-wave-five.png). Координаты фрагментов от верхнего левого угла исходного PNG. Ротонда — (1290, 0), 368×300. Тории — (182, 338), 240×336, увеличены до 360×504. Переиспользованы GUID. Прежние выходы steps, gateBack, gateFront и veil описывают первую версию PR.

## upright

Вход — ObservatoryRotunda из 9b113dd + фрагмент ротонды 01. Файл `exec-378592c0-6ab1-4fcf-82a4-f511b6814b9a.png` — промежуточный вариант.

```text
My game asset. Image 1 is my transparent sprite to edit. Image 2 is the APPROVED design. Repaint the building from image 1 to match the architecture, proportions, richer shadows, brass, golden sun, classical ivory columns, blue roofs, banners and brushwork of image 2 as closely as possible. Output ONLY the single isolated observatory on true transparency. Square sprite. The observatory must have a prominent ROUND armillary sphere of delicate thin brass rings with long diagonal arcs and a large bright golden sun suspended within it, seen against empty alpha. The sphere must read as TALL and nearly circular like in image 2, NOT a flat disc. Strong dark navy blue roof fascia with little gold stars and visibly taller columns with sculpted capitals and golden warm illuminated tall narrow arched windows. Deep strong orange glow in the tall open empty arch on front-left (WITHOUT any crystal, crystal will be added in-game). Hang navy blue and gold star banner on right. Golden edge lighting. Isometric high angle, slightly more top down than image 2. The building stands on a deep projecting round stepped foundation like in image 2 with graceful semicircular marble steps beneath the open entrance facing the viewer and two gold railings. The incoming game road comes FROM THE LEFT at 9 o'clock: form a very short and wide flight of side stairs with low rails directly along the LEFT side pointing LEFT to the edge of frame. Very important, the side stairs must join the building high on the left around 57% down the image. No road or grass, no island, no stone underneath base, no additional props or extraneous shadow, no text, no crystal. Tight crop to the full extent of the building and one attached banner, almost no transparent margins. High quality painterly small fantasy game icon, sharp lines, depth and contrast like image 2.
```

## landing

Вход — upright. Файл `exec-0ccb20bf-f7da-41a1-a7bc-2fe14844677b.png` → `ObservatoryRotunda.png`.

```text
Image 1 is my transparent sprite to edit. Keep the ENTIRE OBSERVATORY EXACTLY IN PLACE, same proportions, same roof and sphere, same colors, two glowing windows to the right of the orange doorway, banner on right and central steps in front. Keep the empty doorway. Only edit the left edge of the building: replace the LEFT side stairs with a MUCH WIDER landing reached directly from the LEFT, so a wide road leading in FROM THE LEFT can meet it. To do so extend the small left-side rear stone wall of these stairs MUCH HIGHER UP THE IMAGE to touch the middle of the far left side of the round tower, above the door level, BEHIND it at 9 o'clock. From the far left edge we should see in this order top to bottom: a low far stone railing and gold finial at 42% from top, then the wide ivory pavement made of tiny steps left to right with perspective, then the near stone railing and golden finial at 72% from the top. This broad side staircase MUST END AT THE LEFT EDGE OF CANVAS like the existing stairs. Do NOT draw any road. The front staircase below the warm empty doorway should remain unchanged. Preserve alpha outside the graphic, no environment or ground, no added margin.
```

## lacquer

Вход — ObservatoryToriiBack из 9b113dd + тории 01. Файл `exec-490f6cdf-c99d-4796-ab42-bab738c5a6a8.png` → `ObservatoryToriiBack.png`.

```text
Edit image 1, the REAR LAYER of my Veilward torii gate sprite. Image 2 is the artistic target, use the EXACT palette, indigo tile seam roof, panel shapes and lighting of image 2 to repaint this rear layer. This is a portion of the gate, so you MUST RETAIN just the single left rear post on a square foot and one hanging lamp left of it, the projecting red crossbar to the right, roof, red swag, gold rope, four hanging small white tassels and central round brass medallion. No right-hand post. No second lamp. No portal, no purple effects, no ground or scenery. Reproduce the rich slightly weathered shaded RED LACQUER with DARK BURGUNDY shadows and softer warm coral-red highlights of the concept, NEVER neon red. The large sculpted ridged roof in midnight INDIGO BLUE tile should curve up at both ends, face slopes down to the RIGHT at about 36 degrees, see reference 2. Deep shadows with finely painted gold edges and ornament on the center round disk, warm bright yellow-white glowing paper lantern hanging on brass hook OUTSIDE left post, navy dark iron protective foot wrapping with square projecting cool gray stone plinth at bottom. Sharp hand painted anime fantasy illustration. Transparent RGBA. No drop shadow, no outline around sprite. Keep framing and silhouette consistent with image 1, upright portrait canvas, single left column.
```

## post

Вход — ObservatoryToriiFront из 9b113dd + lacquer + тории 02. Файл `exec-79c21b7e-e744-41a6-8ce6-98f480c2e4fb.png` → `ObservatoryToriiFront.png`.

```text
Image 1 is my transparent sprite of ONLY the right front post of a torii gate. Redraw it as one SEPARATE front pillar that will be aligned underneath the existing lintel of image 2 to form image 3. Match exact lighting, materials and style of image 2. Important: only the LOWER RED COLUMN on its square foot, short bracket extending right and a single glowing box lamp hanging from the right, like the right pillar from image 3. SHOW ONLY ONE SOLITARY VERTICAL COLUMN on transparent background. No roof or canopy at all, no other pillars or crossbeam. Post has flush flat top end (it will be hidden by lintel in a separate layer), warm red weathered lacquer with dark burgundy shadow and coral highlight facing the lamp, a dark navy iron boot at bottom with gold ornament and a low square cool gray beveled stone plinth exactly as image 2. Small square yellowish white glowing lantern with dark bronze cap hanging on a brass hook on right side of the pillar's upper third. Same high angle isometric view. Canvas portrait, preserve transparent background with no ground, no added drop shadow, no halo except subtle candle light near lamp.
```

## rift

Вход — ObservatoryVeil из 9b113dd + тории 02. Файл `exec-c1dcd222-8089-4677-9e00-8ea1bdacd650.png` → `ObservatoryVeil.png`.

```text
Image 1 is my transparent sprite of only the visual effect portal membrane. Image 2 is the artistic target, specifically the saturated violet glowing magic curtain between the two red pillars. Redraw the portal energy alone for this sprite. Keep an EXACT PARALLELOGRAM silhouette, long vertical edges and both the top and the bottom sloping down from left to right at about 36 degrees (back-left edge higher than right). It must read as a filled luminous silky veil BY ITSELF suspended on alpha transparency without gate, pillars, ground, rope, or scenery. Most of the sprite's interior is opaque richly saturated cool dark indigo-purple, not transparent, with wisps of radiant pure VIOLET magical smoke billowing upward, TWO very bright glowing lilac-white star flares with wisps flowing from them, one at the middle and one near bottom, some tiny sparkles, bright saturated violet-magenta energy on the rippling edges with a very bright fine near-white lavender line of concentrated light at its sloping base. Focus the light on the bottom edge and a billowing column in the centre. Beautiful painterly anime fantasy with faceted dark-purple shards emerging amidst glow and warm violet sparks. Keep the negative dark contrast. NO solid frame, no lines across the center, no large white spiral, no ring or round shape and no inner cut-out. Shape of a vertical parallelogram with 2.2 times as much height as width plus its downward right shear. No hanging objects. Large, fill most of the portrait canvas, transparent outside the filled magic curtain.
```
