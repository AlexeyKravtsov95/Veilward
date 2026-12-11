# Одноэкранный экран кампании — приёмка

База — `9ba2228`, merge [#181](https://github.com/AlexeyKravtsov95/Veilward/pull/181). Unity `6000.3.28f1 (8f082d2fe476)`, macOS `27.0.1 (26A434)` arm64, активная платформа редактора — iOS, Game View на Metal. [Спецификация и критерии](../../CAMP_MENU_MAP.md) · [Исходники иллюстрации и пересборка](../../../ArtSource/UI/InkAndLanterns/README.md) · [Утверждённый макет](https://chatgpt.com/library?file_id=libfile_70ffaddd374c819189cb056fc340c6d1&account_id=personal)

## Кадры Unity Play Mode

### Чистый профиль (`0 / 30`) и профиль с прогрессом (`11 / 30`, выбрана миссия 5)

| Формат и язык | До (main после #181 / CAMP-MAP) | Чистый профиль (`0 / 30`) | Прогресс (`11 / 30`) |
| --- | --- | --- | --- |
| 20:9 RU · 1600×720 | [До](../SANCTUARY-TEMPLE/frames/20x9-campaign.webp) | [20:9 RU clean](frames/20x9-ru-clean.webp) | [20:9 RU progress](frames/20x9-ru-progress.webp) |
| 20:9 EN · 1600×720 | [До](../CAMP-MAP/frames/20x9-en-map.webp) | [20:9 EN clean](frames/20x9-en-clean.webp) | [20:9 EN progress](frames/20x9-en-progress.webp) |
| 16:10 RU · 1600×1000 | [До](../SANCTUARY-TEMPLE/frames/16x10-campaign.webp) | [16:10 RU clean](frames/16x10-ru-clean.webp) | [16:10 RU progress](frames/16x10-ru-progress.webp) |
| 16:10 EN · 1600×1000 | [До](../CAMP-MAP/frames/16x10-en-map.webp) | [16:10 EN clean](frames/16x10-en-clean.webp) | [16:10 EN progress](frames/16x10-en-progress.webp) |

### Контроль пройденной кампании (`30 / 30`, выбрана миссия 10) и награда «Иллюстрация»

| Состояние | 20:9 · 1600×720 | 16:10 · 1600×1000 |
| --- | --- | --- |
| Все 10 миссий пройдены (`30 / 30`, RU) | [20:9 RU completed](frames/20x9-ru-completed.webp) | [16:10 RU completed](frames/16x10-ru-completed.webp) |
| Все 10 миссий пройдены (`30 / 30`, EN) | [20:9 EN completed](frames/20x9-en-completed.webp) | [16:10 EN completed](frames/16x10-en-completed.webp) |
| Награда за 6 звёзд («Иллюстрация») | [20:9 RU illustration](frames/20x9-ru-illustration.webp) | [16:10 EN illustration](frames/16x10-en-illustration.webp) |

Все кадры сняты напрямую из Unity Game View в графическом Play Mode и сжаты командой `cwebp -q 92 -m 6`.

## Что подтверждено визуально по кадрам

- **Первый остров и единая композиция:** остров 1 использует силуэт храма Святилища из #181, парные янтарные фонари и кристалл Сердца Печати в открытом проёме. Иллюстрация (`CampaignIslands.jpg`) хранится отдельным слоем без текста, чисел, маршрута, звёзд и замков; весь маршрут и интерактивные узлы собираются и рисуются в Unity.
- **Один экран без пагинации:** все 10 островов видны одновременно; верхний ряд идёт слева направо `1 → 5`, маршрут плавно разворачивается у правого края `5 → 6` и возвращается по нижнему ряду справа налево `6 → 10`.
- **Читаемость прогресса, прямые цифры и привязка звёзд:** номера миссий `1–10` набраны прямыми цифрами одинаковой высоты (`LegacyRuntime.ttf`, Bold) и выровнены по оптическому центру медальонов (`OpticalTextCentering`), включая двузначную «10» целиком по центру кружка. На кадрах `progress` (`20:9` и `16:10`) одновременно показаны открытые (`1–4`), выбранный (`5`) и закрытые (`6–10`, включая «10» с замком) узлы; на кадрах `completed` (`30 / 30`) показана открытая и выбранная «10» с золотым кольцом; на кадрах `clean` (`0 / 30`) показан выбранный узел `1` и закрытые `2–10`. Положение кружков, маршрута и звёзд сохранено неизменным. Пройденные узлы показывают заработанные звёзды непосредственно под своим кружком, открытый непройденный узел — три пустых контура, выбранный узел выделен золотым кольцом, закрытые узлы показывают номер и маленький замок рядом с кружком. Верхний ряд звёзд не задевает нижний ряд островов, нижний ряд звёзд не задевает нижнюю панель.
- **Открытые острова и единые панели:** острова и их ориентиры не перекрываются табличками, кнопками или подписями ни на `20:9`, ни на `16:10`, ни на `RU`, ни на `EN`. Вверху — `‹ Назад` / `‹ Back`, заголовок `Кампания` / `Campaign` и счётчик `★ X / 30`; внизу — название выбранной миссии, номер и актуальный рекорд, «Иллюстрация» (с прогрессом `0 / 6 ★` до открытия) и «Начать».

## VERIFIED

- **Static checks:** **38/38** self-tests PASS, проверки Unity-проекта PASS (версия, пакеты, `.meta`, GUID, сборки). [Static.txt](reports/Static.txt)
- **EditMode:** **1502/1502** PASS (0 failed, 0 skipped, 0 inconclusive). Включает `BattleSceneBuilderTests.Rebuild_PreservesAuthoredCampaignLayout` для обеих команд (`VEILWARD/Rebuild Campaign Menu` и `VEILWARD/Rebuild Player UI`), `BattleAssetValidator` (включая проверку прямого шрифта цифр и `OpticalTextCentering`), `ProductionUiLayoutTests` (touch floor `≥ 44 pt` на `1136×640 @ 2x` и `raycastTarget`), `AndroidCompatibilityEditModeTests` и `UiStringsTests`. Распакованный архив с метками `REPO`/`HOME` проверен штатным `Scripts/verify_unity_test_results.py`. [EditMode.xml.gz](reports/EditMode.xml.gz)
- **PlayMode (полный графический прогон):** **256/256** PASS (0 failed, 0 skipped, 0 inconclusive), включая все 9 регрессий `CampaignMapPlayModeTests`:
  - чистый профиль (`0 / 30`), профиль с прогрессом (`11 / 30`), полностью пройденная кампания (`30 / 30`);
  - учёт существующих данных миссий, рекордов по версиям (`CampaignCatalog`) и сохранение чекпойнта побайтно при навигации по карте;
  - запуск миссии, повтор миссии с сохранением лучшего результата, защита от повторной команды;
  - открытие награды «Иллюстрация» за 6 звёзд и возврат на тот же выбранный узел кнопкой и клавишей `Escape`;
  - выбор узла после победы (переход к следующей открытой миссии и выбор 10-й миссии после победы в финальной миссии или при ошибке записи);
  - проверка прямых цифр одинаковой высоты, оптического центрирования `1–10` (включая «10» целиком внутри внутреннего диска медальона), отсутствия перекрытий, однозначной привязки звёзд к узлам, читаемости поворота `5 → 6`, safe area, зон тапа `≥ 44` и `GraphicRaycaster` на `20:9` и `16:10` для `RU` и `EN`. Распакованный архив с метками `REPO`/`HOME` проверен штатным `Scripts/verify_unity_test_results.py`. [PlayMode.xml.gz](reports/PlayMode.xml.gz)
- **Git diff hygiene:** `git diff --check origin/main` PASS; `Packages/manifest.json` и `ProjectSettings/ProjectVersion.txt` не менялись; `Battle.unity`, материалы и префабы боя не затронуты.

## Команды воспроизведения

```bash
python3 ArtSource/UI/InkAndLanterns/render_campaign_map.py

editor=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
report="$PWD/TestResults/CAMPAIGN-MAP-V2"
mkdir -p "$report/final-frames"

"$editor" -batchmode -nographics -quit -projectPath "$PWD" \
  -executeMethod Veilward.Editor.BattleSceneBuilder.BuildMainMenu \
  -logFile "$report/BuildMainMenu.log"

PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh

"$editor" -batchmode -nographics --burst-disable-compilation -projectPath "$PWD" -buildTarget iOS \
  -runTests -testPlatform EditMode \
  -testResults "$report/Final2-EditMode.xml" -logFile "$report/Final2-EditMode.log"

VEILWARD_CAMP_MAP_V2_CAPTURE_DIR="$report/final2-frames" caffeinate -dis \
  "$editor" -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation \
  -runTests -testPlatform PlayMode -screen-width 1600 -screen-height 900 \
  -testResults "$report/Final2-PlayMode.xml" -logFile "$report/Final2-PlayMode.log"

python3 Scripts/verify_unity_test_results.py "$report/Final2-EditMode.xml"
python3 Scripts/verify_unity_test_results.py "$report/Final2-PlayMode.xml"
git diff --check origin/main
```

## NOT VERIFIED / BLOCKED

- Проверка на физических устройствах iPhone и Android (включая реальный системный жест Android Back и финальный проход читаемости/safe area на телефоне) не выполнялась в этом PR и остаётся в общем prerelease QA ([#53](https://github.com/AlexeyKravtsov95/Veilward/issues/53), [#54](https://github.com/AlexeyKravtsov95/Veilward/issues/54), [#55](https://github.com/AlexeyKravtsov95/Veilward/issues/55), `AND1-08`).
- Боевые карты и здания у Сердца для миссий 2–10 вне объёма этого PR и остаются отдельными задачами.
