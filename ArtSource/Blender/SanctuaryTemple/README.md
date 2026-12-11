# Рисованный фасад храма Святилища

Храм построен как 2.5D-слой на штатной ортографической камере Veilward. Рисованная архитектура, ступени и каменное гнездо алтаря составляют один спрайт. Плоскость контактной тени использует текстуру из существующего игрового набора. Оригинальные кристалл, руны и импульс сохраняют управление через `SealHeartView`.

## Происхождение

- Спрайт `SanctuaryTempleFacade.png` создан Codex для Veilward 11.12.2026 встроенным инструментом OpenAI ImageGen. [Исходный PNG и импорт Unity](../../../Assets/_Game/Art/Sprites/Battlefield/SanctuaryTempleFacade.png)
- Входные материалы предоставлены владельцем проекта. Это первый остров утверждённой [ночной карты кампании](https://chatgpt.com/library?file_id=libfile_70ffaddd374c819189cb056fc340c6d1&account_id=personal) и штатный кадр Veilward из PR #181. [Базовый кадр](../../../Docs/review/SANCTUARY-TEMPLE/facade/frames/preparation.webp)
- Сначала выполнен эскиз поверх игрового кадра `exec-b6c6c92b-4113-4b69-8deb-84c5cc233bf4`. Затем фасад выделен в прозрачный спрайт и уточнён по предыдущему варианту `exec-5172adad-7e9a-4b97-aece-c2b3cc53d640`. Финальный результат `exec-1cb12115-a5ca-4835-8b68-12fcbb4076c3`. Версия модели и seed в интерфейсе встроенного инструмента отсутствуют. [Эскиз и формулировка задания](../../../Docs/review/SANCTUARY-TEMPLE/rework/README.md)
- Спрайт предназначен для использования и распространения в составе Veilward по условиям проекта и [условиям использования сервиса](https://openai.com/policies/terms-of-use/). Ручная доводка в Unity включает привязку pivot к каменному гнезду, подгонку масштаба и стыка со ступенями, контактную тень и совмещение слоёв реакции на урон.

В Unity используется RGBA-спрайт с ограничением импорта 1024 px, ASTC 6×6 для iOS и Android и материал `Shrine`. Команда `VEILWARD → Rebuild Sanctuary Temple` размещает спрайт и обновляет ссылки. [Предыдущие Blender source и FBX в истории](https://github.com/AlexeyKravtsov95/Veilward/tree/191499f9c9ecee484a56b1de79d374cb4142a220/ArtSource/Blender/SanctuaryTemple)
