# Мельница Сердца — «Сад ветров»

Ветка `feat/wind-garden-heart-windmill` от свежего `main` после #184 (`fda24da`). Референс — четвёртый остров одноэкранной [карты кампании](../OBSERVATORY-HEART/frames/campaign.webp) и исходный кадр боя миссии «Сад ветров». [Спецификация и регрессия](../../WIND_GARDEN_HEART_WINDMILL.md) · [Происхождение, импорт и пересборка арта](../../../ArtSource/WindGardenHeartMill/README.md)

## Правка нижней арки (повторное ревью)

Нижняя часть мельницы перерисована строго под штатную ортографическую камеру Veilward (`ArtSource/WindGardenHeartMill/render_wind_garden_archway.py` + `prepare_wind_garden_mill.py`):

- Каменная арка раскрыта вправо-вперёд навстречу подходу дороги `(5, 2) → (1, 2)`: северная опора садится точно на северный сланцевый бордюр (`z = 2.48`) под мачтами вымпелов, южная опора — на южный сланцевый бордюр (`z = 1.52`) у каменного цоколя мельницы.
- Обе кромки последних плит и сама кладка `BattleRoadFlagstone.png` стыкуются с порогом вровень и по точной фазе UV (`accDist(x) = 18.36382 - x`, `repeats = 0.48`), переходя без зазора под тень свода прямо внутрь проёма.
- Живой бирюзовый кристалл `SealHeartView` и резное бирюзовое гнездо посажены в тёмной сводчатой глубине проёма; верхний силуэт мельницы, 4 лопасти, 2 вымпела, координата финиша `(1, 0, 2)` и все 15 строительных площадок сохранены без изменений.
- Верхний depth-writing слой `Wind Garden Mill Crown` перенесён на `+1.15f` глубже вдоль оси камеры (за трассой врагов на `(5, 2) → (1, 2)`, но перед облаками и туманом фона), благодаря чему голова первой Тени на пороге не клиппится о флагшток и алый вымпел.

| Крупный план стыка без врагов (штатная камера) | Первая Тень на пороге (штатная камера) |
| --- | --- |
| [![Крупный план стыка без врагов](frames/road-join.webp)](frames/road-join.webp) | [![Первая Тень на пороге раскрытой арки](frames/first-shade-threshold.webp)](frames/first-shade-threshold.webp) |

## Сравнение стыка дороги в одном ракурсе

![Сравнение стыка дороги: до, после без врагов и после с первой Тенью на пороге](frames/road-join-comparison.webp)

| Проверка | До | После |
| --- | --- | --- |
| Стык дороги справа и входа (крупно, один ракурс) | [До](frames/before-road-join.webp) | [Без врагов](frames/road-join.webp) · [Первая Тень на пороге](frames/first-shade-threshold.webp) · [С пятой волной](frames/battle-road-join.webp) |
| Подготовка волны (общий кадр) | [До](frames/before-preparation.webp) | [После](frames/preparation.webp) |
| Плотная пятая волна у Сердца (общий кадр) | [До](frames/before-battle.webp) | [После](frames/battle.webp) |

## Два основных кадра Unity Play Mode

| Карта кампании · выбран узел 4 | Плотная пятая волна · враги у Сердца |
| --- | --- |
| [![Узел 4 «Сад ветров»](frames/campaign.webp)](frames/campaign.webp) | [![Плотная пятая волна с врагами у мельницы Сердца и соседними башнями](frames/battle.webp)](frames/battle.webp) |

Основные кадры сняты в `1637×913` (RU), Unity `6000.3.28f1`, macOS arm64 / Metal, активная платформа iOS. Крупные планы стыка вырезаны в одном прямоугольнике `400×300` вокруг `(1.40, 0.78, 2.0)` без перестановки камеры. Эскиз поверх исходного кадра боя: [Эскиз](frames/paintover.webp) · [Задания генерации](PROMPTS.md). Дополнительно: [профиль 20:9 · карта](frames/20x9-campaign.webp) · [профиль 20:9 · подготовка](frames/20x9-preparation.webp) · [профиль 20:9 · плотная волна](frames/20x9-battle.webp) · [профиль 16:10 · карта](frames/16x10-campaign.webp) · [профиль 16:10 · подготовка](frames/16x10-preparation.webp) · [профиль 16:10 · плотная волна](frames/16x10-battle.webp) · [импульс Сердца при потере ОЗ](frames/leak.webp) · [ролик подхода и прорыва](frames/approach.mp4) · [соседние башни `(0,1)`, `(3,1)`, `(3,3)`](frames/neighbor-towers.webp) · [Continue из слота `wind-garden-v1`](frames/continue-v1.webp) · [контроль Святилища](frames/sanctuary-control.webp) · [контроль Моста](frames/bridge-control.webp) · [контроль Обсерватории](frames/observatory-control.webp) · [контроль Туманных террас](frames/mist-terraces-control.webp)

## VERIFIED

### Проверки арт-пайплайна

- **Источник и воспроизводимость:** верхний силуэт мельницы, 4 деревянные лопасти, 2 вымпела и левый каменный барабан берутся из `ArtSource/WindGardenHeartMill/WindGardenHeartMill_Master.jpg`; раскрытая вправо нижняя каменная арка, тёмная сводчатая камера, резное бирюзовое гнездо и фазово-совмещённый порог (`BattleRoadFlagstone.png`) рендерятся детерминированно в Blender `5.3.0` (`ArtSource/WindGardenHeartMill/render_wind_garden_archway.py`), после чего `ArtSource/WindGardenHeartMill/prepare_wind_garden_mill.py` собирает два синхронных `1024×896` RGBA-спрайта с общим pivot в центре бирюзового гнезда `(0.4596, 0.1520)`:
  - `WindGardenHeartMill.png` — мельница, раскрытая вправо каменная арка, тёмный сводчатый проём и порог вровень с обеими кромками дороги (`MAT_Battle_WaterfallBasin`, Queue `2985`, `_DepthWrite = 0`, `_StencilWriteMask = 0`, `sortingOrder = 0`);
  - `WindGardenHeartMillCrown.png` — верхний силуэт крыши, верхних лопастей (`y < 445`) и алого вымпела (`y < 355`) над кромкой острова (`MAT_Battle_Torii`, Queue `2450`, `_DepthWrite = 1`, `_StencilWriteMask = 0`), размещённый на `+1.15f` глубже вдоль оси камеры: полностью отсекает фоновые облака и туман (`Queue 3000`) без шва обрезки и без перекрытия голов врагов на пороге.
- **Импорт и материалы Unity:** для обоих спрайтов проверены `alphaIsTransparency = true`, `mipMapsPreserveCoverage = true`, `maxTextureSize = 1024` и `ASTC 6×6` для `iPhone` и `Android`. Порядок глубины вдоль оси камеры `Crystal < CoreGlow < Back < Crown` и условие `thresholdShadeDepth < crownDepth` подтверждены EditMode-тестом. Новых материалов, шейдеров, Render Features и пакетов не добавлено.
- **Ссылки и повторная сборка:** два последовательных прогона `render_wind_garden_archway.py` → `prepare_wind_garden_mill.py` → `VEILWARD → Rebuild Wind Garden Mission` дали побайтно совпадающие SHA-256 для всех 9 артефактов (два рендера Blender, два спрайта + два `.meta`, `WindGardenRoute.asset`, `P_Environment_WindGarden.prefab` + `.meta`); `IosBuild.ValidateProject` прошла без ошибок. [Лог roundtrip и валидации](reports/Roundtrip.txt)
- **Читаемость кристалла и стыка обеих кромок:** в EditMode проверено совпадение обеих кромок порога (северный и южный бордюры с допуском `< 0.004` viewport) с дорогой `(2.6, 2) → (1, 2)` и посадка живого кристалла (`Crystal Pose` `(0.60, 0.43, 0.43)`) строго ниже внутреннего свода арки; в Play Mode подтверждено кадрами без врагов и с первой Тенью на пороге.
- **Изоляция:** `P_Environment_SealHeart_Ink.prefab`, `Battle.unity` (Святилище), `P_Environment_BridgeBetweenIslands.prefab`, `P_Environment_Observatory.prefab`, `P_Environment_MistTerraces.prefab` и `CampaignIslands.jpg` не изменены; визуально и тестами подтверждено, что мельница применяется только в «Саду ветров».

### Игровые и регрессионные проверки

- Сохранены маршрут `(-6,-1) → (5,-1) → (5,2) → (1,2)`, точка финиша `(1,2)`, все 15 строительных площадок (включая ближайшие `(0,1)`, `(3,1)`, `(3,3)`), баланс (`14 ОЗ`, `245 золота`, `6 волн`, `wind-garden-v1`), импульс Сердца при прорыве (`14 → 13 ОЗ`, `LeakPulseCount == 1`, активный импульс и чистое затухание) и зазор `≥ 15 px` до `Начать волну` на всех 10 профилях и safe areas (включая `20:9` и `16:10`) в покое и при импульсе прорыва.
- Проверены запуск узла 4 с карты кампании, подход первой Тени волны 1 на порог раскрытой арки (`x ≈ 1.68, z = 2.0`), переход по кнопке «Следующая миссия» после победы в Обсерватории (`observatory-v3`) и `Continue` из существующего слота `wind-garden-v1` (пятая волна: 11 быстрых Теней + 4 бронированные Тени, 6 башен) с побайтным сохранением файла чекпойнта и сброшенным импульсом Сердца.

| Проверка | Результат |
| --- | --- |
| EditMode, полный набор | **1535 / 1535**, 0 failed / 0 skipped / 0 inconclusive · [XML](reports/EditMode.xml.gz) |
| EditMode, прицельный (`BattlefieldHybridEditModeTests`) | **59 / 59**, 0 failed / 0 skipped / 0 inconclusive · [XML](reports/Focused-EditMode.xml.gz) |
| PlayMode, полный набор | **271 / 271**, 0 failed / 0 skipped / 0 inconclusive · [XML](reports/PlayMode.xml.gz) |
| PlayMode, профили 20:9 и 16:10 (`WindGardenHeartWindmillPlayModeTests`) | **5 / 5**, 0 failed / 0 skipped / 0 inconclusive · [XML](reports/Profiles.xml.gz) |
| Валидатор распакованных обезличенных XML (`verify_unity_test_results.py`) | **4 / 4 PASS** (до и после `gzip` roundtrip, 0 локальных путей) |
| Статические проверки (`run-static-checks.sh`) | **38 / 38** + version/packages/`.meta`/GUID/asmdef PASS · [Лог](reports/Static.txt) |
| Повторная сборка Blender + спрайты + префаб + `ValidateProject` | **9 / 9** SHA-256 совпали, `ValidateProject: PASS` · [Лог](reports/Roundtrip.txt) |
| `git diff --check origin/main` | PASS |

В приложенных XML локальные пути заменены на безопасные токены `REPO` / `USER` / `TEMP` (без угловых скобок), а валидатор `Scripts/verify_unity_test_results.py` повторно выполнен на распакованных XML после обезличивания.

### Команды воспроизведения

```bash
report="$PWD/TestResults/WIND-GARDEN-HEART"
editor=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
blender=/Applications/Blender.app/Contents/MacOS/Blender
mkdir -p "$report/after" "$report/clip" "$report/profiles"

"$blender" --background --python ArtSource/WindGardenHeartMill/render_wind_garden_archway.py
python3 ArtSource/WindGardenHeartMill/prepare_wind_garden_mill.py
caffeinate -dis "$editor" -batchmode -nographics -quit -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation \
  -executeMethod Veilward.Editor.BattleSceneBuilder.RebuildWindGardenMission -logFile "$report/Rebuild.log"
caffeinate -dis "$editor" -batchmode -nographics -quit -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation \
  -executeMethod Veilward.Editor.IosBuild.ValidateProject -logFile "$report/Validate.log"
caffeinate -dis "$editor" -batchmode -nographics -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation \
  -runTests -testPlatform EditMode -testFilter "BattlefieldHybridEditModeTests" \
  -testResults "$report/Focused-EditMode.xml" -logFile "$report/Focused-EditMode.log"
caffeinate -dis "$editor" -batchmode -nographics -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation \
  -runTests -testPlatform EditMode -testResults "$report/EditMode.xml" -logFile "$report/EditMode.log"
VEILWARD_WIND_GARDEN_HEART_CAPTURE_DIR="$report/after" VEILWARD_WIND_GARDEN_HEART_CLIP_DIR="$report/clip" \
  caffeinate -dis "$editor" -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation \
  -runTests -testPlatform PlayMode -screen-width 1600 -screen-height 900 \
  -testResults "$report/PlayMode.xml" -logFile "$report/PlayMode.log"
VEILWARD_WIND_GARDEN_HEART_CAPTURE_DIR="$report/profiles" VEILWARD_WIND_GARDEN_HEART_CAPTURE_PROFILES=1 \
  caffeinate -dis "$editor" -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation \
  -runTests -testPlatform PlayMode -screen-width 1600 -screen-height 900 \
  -testFilter WindGardenHeartWindmillPlayModeTests \
  -testResults "$report/Profiles.xml" -logFile "$report/Profiles.log"
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
tmp_xml="$(mktemp -d)"
for f in Docs/review/WIND-GARDEN-HEART/reports/*.xml.gz; do
  gunzip -c "$f" > "$tmp_xml/$(basename "$f" .gz)"
done
python3 Scripts/verify_unity_test_results.py "$tmp_xml"
rm -rf "$tmp_xml"
git diff --check origin/main
```

## NOT VERIFIED / BLOCKED

- Финальное дизайн-ревью и измерения производительности/читаемости на физическом телефоне (iPhone / Android) отложены до общего prerelease QA ([#53](https://github.com/AlexeyKravtsov95/Veilward/issues/53) · [#54](https://github.com/AlexeyKravtsov95/Veilward/issues/54) · [#55](https://github.com/AlexeyKravtsov95/Veilward/issues/55)).
- Самостоятельный merge PR не выполняется; требуется независимое ревью и решение владельца.
