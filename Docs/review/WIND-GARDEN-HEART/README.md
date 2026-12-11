# Мельница Сердца — «Сад ветров»

Ветка `feat/wind-garden-heart-windmill` от свежего `main` после #184 (`fda24da`). Референс — четвёртый остров одноэкранной [карты кампании](../OBSERVATORY-HEART/frames/campaign.webp) и исходный кадр боя миссии «Сад ветров». [Спецификация и регрессия](../../WIND_GARDEN_HEART_WINDMILL.md) · [Происхождение, импорт и пересборка арта](../../../ArtSource/WindGardenHeartMill/README.md)

## Эскиз поверх штатного кадра боя

Сначала выполнен эскиз поверх свежего штатного кадра боя «Сада ветров» до внесения изменений в префаб. На нём проверены компактная посадка мельницы на `(1, 2)`, силуэт с четырьмя деревянными лопастями и парой развивающихся вымпелов (алый вымпел и вымпел-карп), открытый каменный проём у основания с живым бирюзовым Сердцем, правый стык ступеней с дорогой и чистый запас высоты до верхнего HUD. [Эскиз](frames/paintover.webp) · [Задания генерации](PROMPTS.md)

## Два основных кадра Unity Play Mode

| Карта кампании · выбран узел 4 | Плотная пятая волна · враги у Сердца |
| --- | --- |
| [![Узел 4 «Сад ветров»](frames/campaign.webp)](frames/campaign.webp) | [![Плотная пятая волна с врагами у мельницы Сердца и соседними башнями](frames/battle.webp)](frames/battle.webp) |

Со штатной камеры одновременно читаются компактная мельница с деревянными лопастями и парой вымпелов, открытый каменный проём у её основания с ярким бирюзовым кристаллом `SealHeartView`, подход плотной пятой волны справа по ветке `(5, 2) → (1, 2)` и соседние башни на `(0, 1)`, `(3, 1)` и `(3, 3)`.

## Сравнение стыка дороги до и после в одном ракурсе

![Сравнение стыка дороги до и после в одном ракурсе](frames/road-join-comparison.webp)

| Проверка | До | После |
| --- | --- | --- |
| Стык дороги справа и входа (крупно, один ракурс) | [До](frames/before-road-join.webp) | [После](frames/road-join.webp) · [С пятой волной у ступеней](frames/battle-road-join.webp) |
| Подготовка волны (общий кадр) | [До](frames/before-preparation.webp) | [После](frames/preparation.webp) |
| Плотная пятая волна у Сердца (общий кадр) | [До](frames/before-battle.webp) | [После](frames/battle.webp) |

Основные кадры сняты в `1637×913` (RU), Unity `6000.3.28f1`, macOS arm64 / Metal, активная платформа iOS. Крупные планы стыка вырезаны в одном прямоугольнике `400×300` вокруг `(1.40, 0.78, 2.0)` без перестановки камеры. Дополнительно: [профиль 20:9 · карта](frames/20x9-campaign.webp) · [профиль 20:9 · подготовка](frames/20x9-preparation.webp) · [профиль 20:9 · плотная волна](frames/20x9-battle.webp) · [профиль 16:10 · карта](frames/16x10-campaign.webp) · [профиль 16:10 · подготовка](frames/16x10-preparation.webp) · [профиль 16:10 · плотная волна](frames/16x10-battle.webp) · [импульс Сердца при потере ОЗ](frames/leak.webp) · [ролик подхода и прорыва](frames/approach.mp4) · [соседние башни `(0,1)`, `(3,1)`, `(3,3)`](frames/neighbor-towers.webp) · [Continue из слота `wind-garden-v1`](frames/continue-v1.webp) · [контроль Святилища](frames/sanctuary-control.webp) · [контроль Моста](frames/bridge-control.webp) · [контроль Обсерватории](frames/observatory-control.webp) · [контроль Туманных террас](frames/mist-terraces-control.webp)

## VERIFIED

### Проверки арт-пайплайна

- **Источник и воспроизводимость:** мастер `ArtSource/WindGardenHeartMill/WindGardenHeartMill_Master.jpg` (`1024×1024`) преобразуется детерминированным скриптом `ArtSource/WindGardenHeartMill/prepare_wind_garden_mill.py` в два синхронных `1024×896` RGBA-спрайта с общим pivot в центре пустого бирюзового гнезда `(0.4673, 0.1462)`:
  - `WindGardenHeartMill.png` — каменное и деревянное основание мельницы, открытый каменный проём, правые горизонтальные ступени со сведением к дороге, четыре деревянные лопасти и пара вымпелов (`MAT_Battle_WaterfallBasin`, Queue `2985`, `_DepthWrite = 0`, `_StencilWriteMask = 0`, `sortingOrder = 0`);
  - `WindGardenHeartMillCrown.png` — верхний силуэт крыши, верхних лопастей (`y < 445`) и алого вымпела (`y < 355`) над кромкой острова (`MAT_Battle_Torii`, Queue `2450`, `_DepthWrite = 1`, `_StencilWriteMask = 0`), размещённый на `+0.01f` за базовым слоем: полностью отсекает фоновые облака и туман (`Queue 3000`) без видимой линии среза и без перекрытия подходящих справа врагов.
- **Импорт и материалы Unity:** для обоих спрайтов проверены `alphaIsTransparency = true`, `mipMapsPreserveCoverage = true`, `maxTextureSize = 1024` и `ASTC 6×6` для `iPhone` и `Android`. Порядок глубины вдоль оси камеры `Crystal < CoreGlow < Back < Crown` подтверждён тестом. Новых материалов, шейдеров, Render Features и пакетов не добавлено.
- **Ссылки и повторная сборка:** два последовательных прогона `prepare_wind_garden_mill.py` + `VEILWARD → Rebuild Wind Garden Mission` дали побайтно совпадающие SHA-256 для всех 7 артефактов (`P_Environment_WindGarden.prefab`, два спрайта + два `.meta`, `WindGardenRoute.asset` + `.meta`); `IosBuild.ValidateProject` прошла без ошибок. [Лог roundtrip и валидации](reports/Roundtrip.txt)
- **Читаемость кристалла и стыка:** живой бирюзовый кристалл `SealHeartView` встроен внутрь открытого каменного проёма (`Crystal Pose` `(0.64, 0.44, 0.44)`) перед контрастной бирюзовой подложкой (`Wind Garden Core Shadow` + `Wind Garden Core Glow`), а правые ступени выровнены по оси `+3°` и ширине последних плит дороги `(5,2) → (1,2)`.
- **Изоляция:** `P_Environment_SealHeart_Ink.prefab`, `Battle.unity` (Святилище), `P_Environment_BridgeBetweenIslands.prefab`, `P_Environment_Observatory.prefab`, `P_Environment_MistTerraces.prefab` и `CampaignIslands.jpg` не изменены; визуально и тестами подтверждено, что мельница применяется только в «Саду ветров».

### Игровые и регрессионные проверки

- Сохранены маршрут `(-6,-1) → (5,-1) → (5,2) → (1,2)`, точка финиша `(1,2)`, все 15 строительных площадок (включая ближайшие `(0,1)`, `(3,1)`, `(3,3)`), баланс (`14 ОЗ`, `245 золота`, `6 волн`, `wind-garden-v1`), импульс Сердца при прорыве (`14 → 13 ОЗ`, `LeakPulseCount == 1`, активный импульс и чистое затухание) и зазор `≥ 15 px` до `Начать волну` на всех 10 профилях и safe areas (включая `20:9` и `16:10`) в покое и при импульсе прорыва.
- Проверены запуск узла 4 с карты кампании, переход по кнопке «Следующая миссия» после победы в Обсерватории (`observatory-v3`) и `Continue` из существующего слота `wind-garden-v1` (пятая волна: 11 быстрых Теней + 4 бронированные Тени, 6 башен) с побайтным сохранением файла чекпойнта и сброшенным импульсом Сердца.

| Проверка | Результат |
| --- | --- |
| EditMode, полный набор | **1535 / 1535**, 0 failed / 0 skipped / 0 inconclusive · [XML](reports/EditMode.xml.gz) |
| EditMode, прицельный (`BattlefieldHybridEditModeTests`) | **59 / 59**, 0 failed / 0 skipped / 0 inconclusive · [XML](reports/Focused-EditMode.xml.gz) |
| PlayMode, полный набор | **271 / 271**, 0 failed / 0 skipped / 0 inconclusive · [XML](reports/PlayMode.xml.gz) |
| PlayMode, профили 20:9 и 16:10 (`WindGardenHeartWindmillPlayModeTests`) | **5 / 5**, 0 failed / 0 skipped / 0 inconclusive · [XML](reports/Profiles.xml.gz) |
| Валидатор распакованных обезличенных XML (`verify_unity_test_results.py`) | **4 / 4 PASS** (до и после `gzip` roundtrip, 0 локальных путей) |
| Статические проверки (`run-static-checks.sh`) | **38 / 38** + version/packages/`.meta`/GUID/asmdef PASS · [Лог](reports/Static.txt) |
| Повторная сборка арта и префаба + `ValidateProject` | **7 / 7** SHA-256 совпали, `ValidateProject: PASS` · [Лог](reports/Roundtrip.txt) |
| `git diff --check` | PASS |

В приложенных XML локальные пути заменены на безопасные токены `REPO` / `USER` / `TEMP` (без угловых скобок), а валидатор `Scripts/verify_unity_test_results.py` повторно выполнен на распакованных XML после обезличивания.

### Команды воспроизведения

```bash
report="$PWD/TestResults/WIND-GARDEN-HEART"
editor=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
mkdir -p "$report/after" "$report/clip" "$report/profiles"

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
git diff --check
```

## NOT VERIFIED / BLOCKED

- Финальное дизайн-ревью и измерения производительности/читаемости на физическом телефоне (iPhone / Android) отложены до общего prerelease QA ([#53](https://github.com/AlexeyKravtsov95/Veilward/issues/53) · [#54](https://github.com/AlexeyKravtsov95/Veilward/issues/54) · [#55](https://github.com/AlexeyKravtsov95/Veilward/issues/55)).
- Самостоятельный merge PR не выполняется; требуется независимое ревью и решение владельца.
