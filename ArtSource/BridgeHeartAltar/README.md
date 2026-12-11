# Алтарь Сердца для миссии «Мост между островами»

Точка финиша второй миссии собрана как 2.5D-слой на штатной ортографической камере Veilward в том же пайплайне, что и финальная версия храма Святилища (`SanctuaryTempleFacade`). Низкий каменный алтарь, ступени с переходом в последние плиты дороги, деревянное ограждение со стойками в стиле переправы, парные янтарные фонари и пустое круглое гнездо составляют единый RGBA-спрайт. Контактная тень использует существующий спрайт `SealHeartGlow` с материалом `MAT_Battle_HeartGlow` и тёмным tint. Оригинальные кристалл, руническое кольцо, свечение и импульс при потере ОЗ сохраняют управление через `SealHeartView`.

## Происхождение

- Исходный мастер `BridgeHeartAltar_Master.jpg` (`1024×1024`) и предварительный эскиз поверх штатного кадра боя (`Docs/review/BRIDGE-HEART/frames/paintover.webp`) созданы 11.12.2026 встроенным генератором изображений (Gemini image-generation tool в Antigravity; точная версия модели и seed интерфейсом инструмента не раскрываются).
- Входные материалы принадлежат проекту VEILWARD: штатный Play Mode кадр боя миссии «Мост между островами», фрагмент второго острова утверждённой ночной карты кампании (`ArtSource/UI/InkAndLanterns/campaign-islands-v2-master.png`) и принятый рисованный фасад Святилища (`Assets/_Game/Art/Sprites/Battlefield/SanctuaryTempleFacade.png`) как стилевой ориентир по материалам и пустому каменному гнезду. [Формулировки заданий](../../Docs/review/BRIDGE-HEART/PROMPTS.md)
- Применимы условия использования Google AI / Gemini; окончательная художественная и правовая приёмка остаются за владельцем проекта.
- Детерминированная подготовка прозрачного runtime-спрайта `Assets/_Game/Art/Sprites/Battlefield/BridgeHeartAltar.png` (`1024×1024` RGBA) выполняется скриптом `ArtSource/BridgeHeartAltar/prepare_bridge_altar.py` (Python 3.12 + Pillow 12.3.0): удаляется внешний белый фон и просветы между верхними/правыми деревянными перилами с дефринжингом контура без светлого ореола, вычисляется точный центр бирюзового гнезда для pivot `(0.5667, 0.4866)`.

## Импорт и пересборка

- В Unity спрайт импортируется с ограничением `1024 px`, `RGBA`, `alphaIsTransparency = true`, `mipMapsPreserveCoverage = true`, `ASTC 6×6` для `iPhone` и `Android`, `PPU = 256`, custom pivot `(0.5667, 0.4866)` и использует существующий материал `Assets/_Game/Art/Materials/InkAndLanterns/Shrine.mat` (`Veilward/InkBattleSprite`).
- Пересборка спрайта из мастера: `python3 ArtSource/BridgeHeartAltar/prepare_bridge_altar.py`.
- Пересборка окружения Моста в Unity: `VEILWARD → Rebuild Bridge Mission` (`Veilward.Editor.BattleSceneBuilder.RebuildBridgeMission`), которая пересобирает `Assets/_Game/Prefabs/Battlefield/P_Environment_BridgeBetweenIslands.prefab` и сохраняет привязку в `Battle.unity` без изменения `P_Environment_SealHeart_Ink.prefab` и других миссий.
