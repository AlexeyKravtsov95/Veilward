# Исходники «Чернила и фонари» для UI.REWORK.1

`menu-master.png` — оригинальная иллюстрация OpenAI ImageGen для VEILWARD, созданная 26.11.2026 с утверждённым `approved-ui-concept.png` в качестве стилевого референса. Исходный результат `exec-6f42dbfb-d177-40e5-8473-4ae6b5fb6fd3.png` сохранён без редактирования. В игре используется JPEG из этого мастера. Текст, иконки и кнопки выводит Unity. Происхождение иллюстрации и права на output описаны в [условиях OpenAI](https://openai.com/policies/terms-of-use/).

После обновления главного меню существующий `MenuBackdrop.jpg` используется как первая награда карты «Святилище фонарей». Просмотр показывает весь спрайт с исходными пропорциями. Используются существующий импорт Single Sprite и тот же GUID.

## Запрос для ImageGen

> Create original painted title-screen background art for VEILWARD, an ink-and-lanterns fantasy tower defense game. Use the provided four-panel approved concept as style reference ONLY, especially lower left. Output one full-bleed widescreen 16:9 illustration, no graphic design mockup, absolutely no lettering, logos, buttons, words, panel borders, UI. The entire left 51% is quiet midnight-indigo ink wash, gentle mist and faint distant islands low in the frame, sufficiently dark for independently rendered ivory title and controls. Right half: a vermilion timber shrine gate with warm hanging paper lanterns, stone steps climbing from lower-right, and a small original ivory-and-coral flame fox guardian perched on the gate ridge. Coral cherry blossoms framing the upper-right and just the extreme upper-left corner, distant cliff silhouettes and waterfalls lower in the frame, a muted apricot moon behind the shrine. Bold ink contour, warm matte gouache, weathered Japanese print paper grain, deep desaturated prussian-blue shadows, refined geometric stylization with lively brush texture. Strong defined shapes, asymmetrical composition, no photorealism. Gate occupies right-center and lower right; left central zone stays dark and visually quiet. Original artwork in the established game palette.

## Иконки и поверхности

`render.py` хранит авторские векторные контуры и градиенты пиктограмм, контуры бумаги и кисти, а также детерминированную фактуру. Он выводит один прозрачный runtime atlas 1024×512, отдельный MenuBackdrop JPEG и координаты слайсов. Растровые размеры, девять сегментов и имена спрайтов фиксирует Unity TextureImporter в `InkUi.png.meta`. Повторить вывод можно командой `python3.12 ArtSource/UI/InkAndLanterns/render.py` с CairoSVG 2.9.0 и Pillow 12.3.0.

Для Review 26.11.2026 отрисованы восемь отдельных силуэтов поверхностей. Один тонкий контур, матовые градиенты и слабые следы пигмента в углах сохраняют читаемость при растяжении 9-slice. [Кадры GameView](../../../Docs/review/UI.REWORK.1/polish/README.md)

Для UI.REWORK.2 в `render.py` добавлены шесть оригинальных векторных контуров боя `BurnBadge`, `WetBadge`, `GustBadge`, `CrackBadge`, `SteamBadge`, `StormBadge`. Векторные мастера и матовая рамка находятся в том же файле. Слайсы 68×68 заняли свободную нижнюю строку 1024×512 без изменения прежних координат, fileID или import settings.

В первой ревизии #157 общая подложка получила прозрачные поля, матовую чернильную заливку и тонкий приглушённый контур. Burn получил наклонённый раздвоенный силуэт в тёплой палитре, Wet сохранил симметричную голубую каплю. Источник правки — векторные мастера VEILWARD в `render.py`. Пересборка использует те же шесть слайсов и существующий TextureImporter.

После сравнения на профиле Honor 16:10 владелец одобрил Burn и Wet без рамок. Все шесть спрайтов боя используют собственные контуры, цвет и масштаб с мягкой тенью по силуэту вместо подложки. Те же спрайты отображаются над Тенями и на тёмном HUD Стража.

Заголовки используют Cormorant Garamond Bold Italic, Christian Thalmann / The Cormorant Project Authors, [upstream 0167848](https://github.com/CatharsisFonts/Cormorant/tree/016784836d2ad47bc4c62b7f504a0a5875d85aeb). [SIL Open Font License 1.1](OFL-Cormorant.txt) сохранена рядом. Шрифт встроенных контролов и динамического мелкого текста взят из Unity 6000.3.28f1 (`LegacyRuntime.ttf`).

## Иллюстрации главного меню и кампании (#60)

9 декабря 2026 г. две оригинальные иллюстрации созданы встроенным OpenAI ImageGen по утверждённому концепту VEILWARD. Для арта использован только предоставленный владельцем концепт. Сервис указал имена результатов. Версия модели и seed неизвестны. [Концепт](https://chatgpt.com/library?file_id=libfile_9ebb45eb8f10819199e8fd418f26446e&account_id=personal) · [Условия использования OpenAI](https://openai.com/policies/terms-of-use/)

| Runtime asset | Мастер ImageGen | Размер |
| --- | --- | --- |
| `CampaignMenu.jpg` | `exec-83c8825d-d306-4acf-92cc-8082a5d95f14.png` | 1860×845 |
| `CampaignIslands.jpg` | `exec-69ba7ab5-3b3f-455d-810f-ecbcf4c5a82a.png` | 1859×846 |

Из обоих мастеров получен JPEG командой `sips -s format jpeg -s formatOptions 87 <master.png> --out <runtime.jpg>`. Unity импортирует JPEG как Single Sprite без mipmaps. Команда `VEILWARD → Rebuild Campaign Menu` пересобирает сцену и сохраняет существующие данные списка миссий. Подписи, замки, звёзды и маршрут рисует uGUI.

Запрос для фона меню:

> Use only the TOP half of reference for visual style and composition. Generate ONE clean production game menu background, wide 2.2:1, no split screen. Right half: original white and scarlet fox spirit resting on ornate shrine roof, amber hanging lanterns and pink sakura. Indigo night sky and moon, distant tiny floating temples and clouds. Left 42 percent is dark quiet blue sky with subtle clouds for overlaid UI. Painted Japanese fantasy key art, follow exact visual palette, elegant brushwork. No title, text, buttons, frames, or interface.

Запрос для карты:

> Use only the BOTTOM half of reference for art direction. Generate ONE clean production game campaign background, extra wide landscape 2.2:1. Exactly three distinct floating rock islands with grassy plateaus evenly spaced across canvas at x 19%, 50%, 81%, all around the same vertical level. Left has warm Japanese sanctuary pagoda and pink flowering tree. Middle has arched stone bridge between parts of its rocky plateau and warm lanterns. Right has observatory temple with large brass armillary rings. Waterfalls, pink cherry blossom trees, blue night clouds. Quiet indigo space in top 14% and bottom 15% for UI. Island ground tops around 52-56% down from canvas top, with room in front of landmarks for later node markers. Painterly rich fantasy artwork like the reference. REMOVE all UI elements; no text, label, badge, button, lock, line, route, stars, number, glyph, divider or banner.

## Одноэкранная карта кампании (10 островов)

11 декабря 2026 г. фоновый слой `CampaignIslands.jpg` обновлён под утверждённый одноэкранный макет из десяти островов (два ряда по пять: 1–5 сверху слева направо, 6–10 снизу справа налево), с сохранением пути файла, `.meta` и GUID.

- **Происхождение иллюстрации:** мастер `campaign-islands-v2-master.png` (`1344×756`, 16:9) создан 11.12.2026 встроенным генератором изображений (Gemini image-generation tool в Antigravity; версия/seed не раскрываются интерфейсом инструмента) на базе входных материалов, предоставленных владельцем проекта: утверждённого макета ночной карты десяти островов (`Ночная карта кампании парящих островов.png`), рисованного фасада храма Святилища из PR #181 (`Assets/_Game/Art/Sprites/Battlefield/SanctuaryTempleFacade.png`) и спрайта Сердца Печати (`Assets/_Game/Art/Sprites/Battlefield/SealHeartCrystal.png`). Все элементы UI (панели, текст, номера, узлы, маршрут, звёзды, замки) полностью исключены из растрового слоя. Права на использование входных материалов принадлежат владельцу проекта; применимы условия использования Google AI / Gemini; финальная приёмка и правовая проверка остаются за владельцем.
- **Ручная/детерминированная обработка и UI-спрайты:** скрипт `ArtSource/UI/InkAndLanterns/render_campaign_map.py` (Python 3 + Pillow 12.3.0 + CairoSVG) аккуратно расширяет тёмную облачную полосу под первым рядом (+34 px) и звёздные края (+38 px слева, +92 px справа для разворота маршрута `5 → 6`), мягко сводит внешние края к единому ночному градиенту (`1474×658`, aspect `2.240`, JPEG q=91 → `Assets/_Game/Art/UI/InkAndLanterns/CampaignIslands.jpg`) и отдельно рендерит 9 авторских векторных RGBA-спрайтов карты в `Assets/_Game/Art/UI/InkAndLanterns/CampaignMap/` (кружок узла, кольцо, золотое свечение выбора, заполненная/пустая звёзды, маленький замок, 3-slice капсульные кнопки с `PPU = 200` и градиент ночного неба). Атлас `InkUi.png` и все прежние GUID не изменяются.
- **Пересборка:** `python3 ArtSource/UI/InkAndLanterns/render_campaign_map.py`, затем в Unity `VEILWARD → Rebuild Campaign Menu` или `VEILWARD → Rebuild Player UI` (обе команды сохраняют авторскую раскладку позиций узлов из `MainMenu.unity`).
- **Бирюзовый акцент узла 2 (11.12.2026):** в `campaign-islands-v2-master.png` локальной маской у правого конца моста на втором острове добавлен небольшой каменный постамент с бирюзовым кристаллом Сердца (создано тем же встроенным генератором изображений по фрагменту второго острова и цвету кристалла первого острова; все остальные 9 островов и фон сохранены попиксельно), после чего `CampaignIslands.jpg` пересобран через `render_campaign_map.py` с сохранением прежнего пути, `.meta` и GUID.

## ART.POLISH.1 · Пять боевых иконок

15 декабря 2026 г. Для VEILWARD в этой задаче Codex (OpenAI, GPT-6) задал новые векторные контуры, заливки, отражения и градиенты в [Battle](Battle). Вход — ТЗ владельца из `Veilward_ART_POLISH_1_Agent_Kit.zip`, рекомендация B · A · B · B · B. Оригиналы [Stone1Spirit](../../../Assets/_Game/Art/Sprites/InkAndLanterns/Stone1Spirit.png) и [WardenStride0](../../../Assets/_Game/Art/Sprites/InkAndLanterns/WardenStride0.png) служат ориентирами для налобника и маски. Полноразмерные портреты, сам хранитель и анимация Стража остались прежними.

| Векторный мастер | Спрайт и назначение |
|---|---|
| [Stone](Battle/Stone.svg) | 80×80, элемент и Magma в TowerDisplay, четвёртая основа, рецепты и Изъян доспеха в BlessingPanel |
| [Heart](Battle/Heart.svg) | 80×80, Heart Icon рядом с Heart Value |
| [Warden](Battle/Warden.svg) | 80×80, отдельный Warden Mask в Boss Panel. У маски есть верхний и нижний отступ для рогов и подбородка |
| [CrackBadge](Battle/CrackBadge.svg) | 68×68, светлый камень с тёмным разветвлением |
| [FractureBadge](Battle/FractureBadge.svg) | 68×68, расколотый щит. Левое плечо скошено ниже числа урона в русском HUD |

**Происхождение.** Концепт владельца — лист OpenAI ChatGPT Image Generation от 15 декабря 2026 г., SHA-256 `d6b81b17f66824369e5954777ea942891a88498aa1d7aadbd286186cc592d0cf`. В `Concept_Source.txt` архива (SHA-256 `e4d0dd83e4de64256a70a9d56ce9d4cb4cdc406dae49acfa2cb8834376665f19`) сохранены исходный запрос на две строки вариантов «Чернила и фонари» и хеши входов. Хеши обеих иллюстраций выше и [кадра HYBRID.3](../../../Docs/review/HYBRID.3/after/20x9/rift-warden.png) сверены. Версия графической модели, seed и job ID не предоставлены. В готовых иконках нет пикселей листа, сторонних шрифтов, картинок или моделей. Новая генерация через графический сервис не выполнялась. Задание владельца предусматривает использование в проекте. Отдельная лицензия на распространение листа не предоставлена. [Условия OpenAI](https://openai.com/policies/terms-of-use/). Подтверждение прав на входные материалы и коммерческая приёмка остаются за владельцем.

**Повторная сборка** из корня проекта с Python 3.12, CairoSVG 2.9.0 и Pillow 12.3.0.

```sh
python3.12 ArtSource/UI/InkAndLanterns/render.py
python3.12 Docs/review/ART.POLISH.1/tests/verify.py
git diff --exit-code -- Assets/_Game/Art/UI/InkAndLanterns ArtSource/UI/InkAndLanterns/slices.json
```

Рендер читает SVG напрямую, растеризует с тройным разрешением и уменьшает до размера слайса. Общая тень по альфе применяется только к статусам. Для импорта достаточно открыть проект Unity 6000.3.28f1. В существующей `InkUi.png.meta` уже сохранён созданный Unity слайс FractureBadge (449, 6, 68, 68) от нижнего левого угла. Сохранить метаданные при пересборке. Изменение рисунка не требует пересоздания сцены. Для проверки с нуля последовательно выполнить `BattleSceneBuilder.Build`, `InkBattleArtBuilder.RebuildGroundEnemies` и `InkBattleArtBuilder.ImportAndBindFlyer` в пространстве имён `Veilward.Editor`. В меню VEILWARD это P1.4b Build, затем Ink and Lanterns → Rebuild ground enemies и Import and bind Flyer. Эти команды перезаписывают сцены и префабы. [Кадры и проверка ссылок](../../../Docs/review/ART.POLISH.1/README.md).
