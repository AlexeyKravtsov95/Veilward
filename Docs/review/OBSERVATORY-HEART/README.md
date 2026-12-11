# Армиллярное Сердце — «Обсерватория»

Ветка `feat/observatory-heart-armillary` от свежего `main` после #183 (`7f84cc9`). Референс — третий узел одноэкранной [карты кампании](../BRIDGE-HEART/frames/campaign.webp) и исходный кадр боя миссии «Обсерватория». [Спецификация и регрессия](../../OBSERVATORY_HEART_ARMILLARY.md) · [Происхождение, импорт и пересборка арта](../../../ArtSource/ObservatoryHeartArmillary/README.md)

## Эскиз поверх штатного кадра боя

Сначала выполнен эскиз поверх свежего штатного кадра боя Обсерватории до внесения изменений в префаб. На нём проверены компактная посадка на `(5, 3)`, круглое резное каменное основание со ступенями встык к последним плитам дороги, открытый ракурс трёх перекрещивающихся золотых колец армиллярной сферы с живым бирюзовым кристаллом в центре и чистый запас высоты до кнопки `Начать волну`. [Эскиз](frames/paintover.webp) · [Задания генерации](PROMPTS.md)

## Два основных кадра Unity Play Mode

| Карта кампании · выбран узел 3 | Пятая волна · Рой у Сердца |
| --- | --- |
| [![Узел 3 «Обсерватория»](frames/campaign.webp)](frames/campaign.webp) | [![Пятая волна с Роем у армиллярного Сердца и соседними башнями](frames/battle.webp)](frames/battle.webp) |

Со штатной камеры одновременно читаются компактная армиллярная сфера с золотыми кольцами на резном каменном основании, живой бирюзовый кристалл `SealHeartView` в центре сферы (задний венец колец за кристаллом и передняя экваториальная дуга перед его нижней кромкой), подход духов Роя по верхней ветке `(3, 3) → (5, 3)` и соседние башни на `(3, 2)` и `(3, 4)`.

## Сравнение стыка дороги до и после в одном ракурсе

![Сравнение стыка дороги до и после в одном ракурсе](frames/road-join-comparison.webp)

| Проверка | До | После |
| --- | --- | --- |
| Стык дороги и основания (крупно, один ракурс) | [До](frames/before-road-join.webp) | [После](frames/road-join.webp) · [С Роем у ступеней](frames/battle-road-join.webp) |
| Подготовка волны (общий кадр) | [До](frames/before-preparation.webp) | [После](frames/preparation.webp) |
| Пятая волна с Роем у Сердца (общий кадр) | [До](frames/before-battle.webp) | [После](frames/battle.webp) |

Основные кадры сняты в `1637×913` (RU), Unity `6000.3.28f1`, macOS arm64 / Metal, активная платформа iOS. Крупные планы стыка вырезаны в одном прямоугольнике `400×300` вокруг `(4.5, 0.72, 3.0)` без перестановки камеры. Дополнительно: [профиль 20:9 · карта](frames/20x9-campaign.webp) · [профиль 20:9 · подготовка](frames/20x9-preparation.webp) · [профиль 16:10 · подготовка](frames/16x10-preparation.webp) · [импульс Сердца при потере ОЗ](frames/leak.webp) · [ролик подхода и прорыва](frames/approach.mp4) · [соседние башни `(3,2)` и `(3,4)`](frames/neighbor-towers.webp) · [Continue из `observatory-v2`](frames/continue-v2.webp) · [Continue из `observatory-v3`](frames/continue-v3.webp) · [контроль Святилища](frames/sanctuary-control.webp) · [контроль Моста](frames/bridge-control.webp) · [контроль Сада ветров](frames/wind-garden-control.webp)

## VERIFIED

### Проверки арт-пайплайна

- **Источник и воспроизводимость:** мастер `ArtSource/ObservatoryHeartArmillary/ObservatoryHeartArmillary_Master.jpg` (`1024×1024`) преобразуется детерминированным скриптом `ArtSource/ObservatoryHeartArmillary/prepare_observatory_armillary.py` в три синхронных `1024×1024` RGBA-спрайта с общим pivot в центре бирюзового гнезда `(0.5803, 0.4914)`:
  - `ObservatoryHeartArmillaryBack.png` — каменное основание, ступени, три латунных навершия, бирюзовое гнездо и основа колец (`MAT_Battle_WaterfallBasin`, Queue `2985`, `_DepthWrite = 0`, `_StencilWriteMask = 0`, `sortingOrder = 0`);
  - `ObservatoryHeartArmillaryCrown.png` — верхний венец золотых колец над краем острова (`MAT_Battle_Torii`, Queue `2450`, `_DepthWrite = 1`, `_StencilWriteMask = 0`), отсекающий фоновый туман за горизонтом острова;
  - `ObservatoryHeartArmillaryFront.png` — передняя экваториальная дуга золотого кольца (`MAT_Battle_WaterfallBasin`, Queue `2985`, `_DepthWrite = 0`, `_StencilWriteMask = 0`, `sortingOrder = 1`), проходящая перед нижней кромкой кристалла.
- **Импорт и материалы Unity:** для всех трёх спрайтов проверены `alphaIsTransparency = true`, `mipMapsPreserveCoverage = true`, `maxTextureSize = 1024` и `ASTC 6×6` для `iPhone` и `Android`. Порядок глубины вдоль оси камеры `Front < Crystal < Crown < Back` подтверждён тестом. Новых материалов, шейдеров, Render Features и пакетов не добавлено.
- **Ссылки и повторная сборка:** два последовательных прогона `prepare_observatory_armillary.py` + `VEILWARD → Rebuild Observatory Mission` дали побайтно совпадающие SHA-256 для всех 10 артефактов (`P_Environment_Observatory.prefab`, `MAT_Observatory_Armillary.mat`, три спрайта + три `.meta`, `ObservatoryRoute.asset`, `ObservatoryChevron.asset`); `IosBuild.ValidateProject` прошла без ошибок. [Лог roundtrip и валидации](reports/Roundtrip.txt)
- **Иерархия фокуса и читаемость кристалла:** западная декоративная сфера уменьшена (`scale 0.62`, высота ~`1.15 u`) и приглушена (`MAT_Observatory_Armillary` `_BaseColor = (0.62, 0.67, 0.69)`), а живой бирюзовый кристалл увеличен внутри венца колец (`Crystal Pose` `(0.74, 0.58, 0.58)`) и поддержан контрастной бирюзовой подложкой (`Observatory Core Shadow` + `Observatory Core Glow` за кристаллом) при неизменной посадке алтаря и стыке ступеней с дорогой.
- **Изоляция:** `P_Environment_SealHeart_Ink.prefab`, `Battle.unity` (Святилище), `P_Environment_BridgeBetweenIslands.prefab`, `P_Environment_WindGarden.prefab` и `CampaignIslands.jpg` не изменены; визуально и тестами подтверждено, что армиллярное Сердце применяется только в Обсерватории.

### Игровые и регрессионные проверки

- Сохранены маршрут `(-6,-2) → (3,-2) → (3,1) → (-3,1) → (-3,3) → (5,3)`, точка финиша `(5,3)`, все 15 строительных площадок (включая соседние `(3,2)` и `(3,4)`), баланс (`14 ОЗ`, `175 золота`, `6 волн`), импульс Сердца при прорыве Роя (`14 → 13 ОЗ`, `LeakPulseCount == 1`, активный импульс и чистое затухание) и зазор `≥ 15 px` до `Начать волну` на всех 10 профилях и safe areas в покое и при импульсе прорыва.
- Проверены запуск узла 3 с карты кампании, переход по кнопке «Следующая миссия» после победы на Мосту и `Continue` из слотов `observatory-v2` (исходные правила пятой волны: 12 Теней + 4 бронированные Тени без Роя) и `observatory-v3` (`Docs/review/ANDROID-PRERELEASE-318/replay/observatory-v3-w5-preparation.json`: 18 духов Роя по 44 ОЗ + 4 бронированные Тени) с побайтным сохранением файлов.

| Проверка | Результат |
| --- | --- |
| EditMode, полный набор | **1524 / 1524**, 0 failed / 0 skipped / 0 inconclusive · [XML](reports/EditMode.xml.gz) |
| EditMode, прицельный (`BattlefieldHybridEditModeTests;ObservatoryMissionTests`) | **55 / 55**, 0 failed / 0 skipped / 0 inconclusive · [XML](reports/Focused-EditMode.xml.gz) |
| PlayMode, полный набор | **266 / 266**, 0 failed / 0 skipped / 0 inconclusive · [XML](reports/PlayMode.xml.gz) |
| PlayMode, профили 20:9 и 16:10 (`ObservatoryHeartArmillaryPlayModeTests`) | **5 / 5**, 0 failed / 0 skipped / 0 inconclusive · [XML](reports/Profiles.xml.gz) |
| Валидатор распакованных обезличенных XML (`verify_unity_test_results.py`) | **4 / 4 PASS** (до и после `gzip` roundtrip, 0 локальных путей) |
| Статические проверки (`run-static-checks.sh`) | **38 / 38** + version/packages/`.meta`/GUID/asmdef PASS · [Лог](reports/Static.txt) |
| Повторная сборка арта и префаба + `ValidateProject` | **10 / 10** SHA-256 совпали, `ValidateProject: PASS` · [Лог](reports/Roundtrip.txt) |
| `git diff --check` | PASS |

В приложенных XML локальные пути заменены на безопасные токены `REPO` / `USER` / `TEMP` (без угловых скобок), а валидатор `Scripts/verify_unity_test_results.py` повторно выполнен на распакованных XML после обезличивания.

### Команды воспроизведения

```bash
report="$PWD/TestResults/OBSERVATORY-HEART"
editor=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
mkdir -p "$report/after" "$report/clip" "$report/profiles"

python3 ArtSource/ObservatoryHeartArmillary/prepare_observatory_armillary.py
caffeinate -dis "$editor" -batchmode -nographics -quit -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation \
  -executeMethod Veilward.Editor.BattleSceneBuilder.RebuildObservatoryMission -logFile "$report/Rebuild.log"
caffeinate -dis "$editor" -batchmode -nographics -quit -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation \
  -executeMethod Veilward.Editor.IosBuild.ValidateProject -logFile "$report/Validate.log"
caffeinate -dis "$editor" -batchmode -nographics -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation \
  -runTests -testPlatform EditMode -testFilter "BattlefieldHybridEditModeTests;ObservatoryMissionTests" \
  -testResults "$report/Focused-EditMode.xml" -logFile "$report/Focused-EditMode.log"
caffeinate -dis "$editor" -batchmode -nographics -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation \
  -runTests -testPlatform EditMode -testResults "$report/EditMode.xml" -logFile "$report/EditMode.log"
VEILWARD_OBSERVATORY_HEART_CAPTURE_DIR="$report/after" VEILWARD_OBSERVATORY_HEART_CLIP_DIR="$report/clip" \
  caffeinate -dis "$editor" -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation \
  -runTests -testPlatform PlayMode -screen-width 1600 -screen-height 900 \
  -testResults "$report/PlayMode.xml" -logFile "$report/PlayMode.log"
VEILWARD_OBSERVATORY_HEART_CAPTURE_DIR="$report/profiles" VEILWARD_OBSERVATORY_HEART_CAPTURE_PROFILES=1 \
  caffeinate -dis "$editor" -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation \
  -runTests -testPlatform PlayMode -screen-width 1600 -screen-height 900 \
  -testFilter ObservatoryHeartArmillaryPlayModeTests \
  -testResults "$report/Profiles.xml" -logFile "$report/Profiles.log"
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
tmp_xml="$(mktemp -d)"
for f in Docs/review/OBSERVATORY-HEART/reports/*.xml.gz; do
  gunzip -c "$f" > "$tmp_xml/$(basename "$f" .gz)"
done
python3 Scripts/verify_unity_test_results.py "$tmp_xml"
rm -rf "$tmp_xml"
git diff --check
```

## NOT VERIFIED / BLOCKED

- Финальное дизайн-ревью и измерения производительности/читаемости на физическом телефоне (iPhone / Android) отложены до общего prerelease QA ([#53](https://github.com/AlexeyKravtsov95/Veilward/issues/53) · [#54](https://github.com/AlexeyKravtsov95/Veilward/issues/54) · [#55](https://github.com/AlexeyKravtsov95/Veilward/issues/55)).
- Самостоятельный merge PR не выполняется; требуется независимое ревью и решение владельца.
