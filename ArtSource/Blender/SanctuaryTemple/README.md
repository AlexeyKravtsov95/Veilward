# Храм Святилища

Храм и атлас созданы для Veilward 11.12.2026. Автор геометрии и атласа — Codex в рамках работы над проектом. Редактируемый источник — `Environment_SanctuaryTemple.blend`, процедурное построение — `build_temple.py`. Цветовой атлас нарисован процедурно. Внешние модели и текстуры не импортировались. Файлы предназначены для использования и распространения в составе Veilward по условиям проекта.

[Ночная карта кампании парящих островов](https://chatgpt.com/library?file_id=libfile_70ffaddd374c819189cb056fc340c6d1&account_id=personal) использована как утверждённый визуальный референс. В бою воспроизведены загнутые карнизы, тёмный сланец, красные стойки, шнур, парные янтарные фонари и каменные ступени. Западные ступени продолжают существующую дорогу. Экран кампании использует прежний рисунок Святилища из `CampaignIslands.jpg` и существующий спрайт `SealHeartCrystal.png`. Происхождение этих двух ассетов описано в [UI](../../UI/InkAndLanterns/README.md) и [Battlefield](../../InkAndLanterns/Battlefield/PROVENANCE.md).

## Пересборка

Из корня проекта в Blender 5.3.0:

```bash
blender -b -t 4 --python-exit-code 1 --python ArtSource/Blender/SanctuaryTemple/build_temple.py
blender -b -t 4 --python-exit-code 1 --python ArtSource/Blender/SanctuaryTemple/verify_temple.py
```

Первая команда сохраняет `.blend` с упакованным атласом, FBX и PNG 512×512. Для ручной правки откройте `.blend` и экспортируйте единственный mesh в FBX с осями Forward `-Z`, Up `Y`, Apply Scalings `FBX Units Scale`, без анимации. Единица Blender равна одному метру, а pivot расположен на уровне дороги. Команда `VEILWARD → Rebuild Sanctuary Temple` в Unity обновляет ссылки в `Battle` и `MainMenu`. При штатной полной пересборке сцен используются те же методы размещения.

Unity использует один материал Universal Render Pipeline/Unlit и одну текстуру. Свечение фонарей входит в атлас. Контактные тени и грани формируются запечёнными тонами. У модели отсутствуют источники света и коллайдеры.
