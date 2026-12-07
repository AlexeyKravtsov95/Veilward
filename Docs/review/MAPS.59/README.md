# Кромка островов, строительство и Сердце · #59

[Спецификация и регрессии MAP59-01…04](specification.md). База `7da5479` (merge #152).

[Повторный проход кромки — актуальные PNG, крупные планы и изоляция](rim/README.md). Кадры и контрольные суммы ниже относятся к первому проходу `70cfe2a`.

## Кадры Unity Play Mode

Unity 6000.3.28f1, macOS 27.0.1 arm64, Apple M4 Pro / Metal, профиль Mobile. Полные кадры Game View — 1637×913, штатная камера `Battle.unity`. Для съёмки использован отдельный временный профиль с завершённым обучением и доступными миссиями. На каждой карте выбран FLAME, установлена одна и та же башня до и после. Кадр боя снят после 20 фиксированных тиков первой волны. Крупные планы вырезаны по одинаковым прямоугольникам из кадров той же камеры.

| Карта | Подготовка | Выбор клетки | Башня установлена | Первая волна | Сердце крупно |
| --- | --- | --- | --- | --- | --- |
| Святилище | [До](sanctuary-before-preparation.webp) · [После](sanctuary-after-preparation.webp) | [До](sanctuary-before-selection.webp) · [После](sanctuary-after-selection.webp) | [До](sanctuary-before-built.webp) · [После](sanctuary-after-built.webp) | [До](sanctuary-before-combat.webp) · [После](sanctuary-after-combat.webp) | [До, после и потеря HP](sanctuary-heart.webp) |
| Мост | [До](bridge-before-preparation.webp) · [После](bridge-after-preparation.webp) | [До](bridge-before-selection.webp) · [После](bridge-after-selection.webp) | [До](bridge-before-built.webp) · [После](bridge-after-built.webp) | [До](bridge-before-combat.webp) · [После](bridge-after-combat.webp) | [До, после и потеря HP](bridge-heart.webp) |
| Обсерватория | [До](observatory-before-preparation.webp) · [После](observatory-after-preparation.webp) | [До](observatory-before-selection.webp) · [После](observatory-after-selection.webp) | [До](observatory-before-built.webp) · [После](observatory-after-built.webp) | [До](observatory-before-combat.webp) · [После](observatory-after-combat.webp) | [До, после и потеря HP](observatory-heart.webp) |

[Видео импульса Сердца на трёх картах](heart-leak.mp4) собрано из последовательных кадров фиксированных тиков после первого реального прорыва. Дорожка звука в этом ролике отсутствует. Запуск клипа `HeartDamage` проверен на источнике Unity на каждой карте. Полные кадры на шестом тике импульса — [Святилище до](sanctuary-before-leak.webp) / [после](sanctuary-after-leak.webp), [Мост до](bridge-before-leak.webp) / [после](bridge-after-leak.webp), [Обсерватория до](observatory-before-leak.webp) / [после](observatory-after-leak.webp).

## Изоляция кромки

![Кромка плато до и после. Святилище, Мост и Обсерватория сверху вниз](edge-comparison.webp)

Тест временно отключал дорогу, декор, площадки и другие слои окружения по группам, затем менял только материал плато или видимость скалы. В контрольном кадре солнце отключено. Пиксели поверхности совпали с кадром при включённом солнце. Шахматная текстура на плато показала ровную планарную развёртку. Однотонный материал на обоих мешах показал плотный стык, а проверка вершин подтвердила совпадение контуров.

Резкая полоса совпала с верхним поясом скалы. Старый UV начинал выборку с `v = 0.968`, у конца короткого цветового перехода в существующей текстуре. Цвет пояса резко отличался от края обоих покрытий. На плато «Святилища» дополнительно остались запечённые контур, пятна декора и широкие тёмные мазки. «Мост» и «Обсерватория» использовали рисунок того же фрагмента луга и отдельную затемняющую маску кромки. Пятна остались при скрытой скале и исчезли при однотонном плато.

[Изоляция «Святилища»](sanctuary-isolation.webp) · [Изоляция «Моста»](bridge-isolation.webp) · [Изоляция «Обсерватории»](observatory-isolation.webp)

- `terrain-only` показывает плато и скалу после скрытия наложенных слоёв.
- `unlit-check` повторяет кадр с отключённым солнцем.
- `top-only` показывает плато со штатной текстурой при скрытой скале.
- `flat-top` возвращает скалу и задаёт плато ровный цвет. `flat-seam` задаёт тот же цвет обоим мешам.
- `top-uv` показывает шахматную текстуру плато и ровный цвет скалы. `after` показывает результат со всеми штатными слоями.

Новое покрытие использует мелкое зерно кисти из существующего Концепта A, мягкий переход к общему тону мха и прежние дорожные тени «Святилища». Верхний ряд UV скалы начинается с `v = 1`. Кладка подходит к прежним ступеням и основанию Сердца на всех трёх картах. Контур, геометрия, камера и игровые данные сохранены. [Исходники и происхождение текстур](../../../ArtSource/InkAndLanterns/Battlefield/PROVENANCE.md#стык-плато-и-скалы--59)

## VERIFIED

- Play Mode проверил центры всех 317 клеток в штатной проекции, вывод контекстных меток по legal build mask и одно полноценное касание через Input System на каждой карте. После подтверждения башня появилась в центре выбранной клетки, а разметка закрылась.
- На каждой карте проверены старт из Main Menu, потеря HP с импульсом и `HeartDamage` и файловый Continue после прерванного боя. Continue вернул нужное окружение, сохранённую башню, здоровье и золото начала волны, а также спокойное состояние Сердца. Переходы «Святилище» → «Мост» → «Обсерватория» проверены боевыми сценариями кампании. [Победа в «Святилище»](sanctuary-next-mission.webp) · [Победа на «Мосту»](bridge-next-mission.webp)
- Три PNG воспроизведены побайтно с Pillow 12.3.0. SHA-256 всех 34 PNG и 11 мастеров совпали с манифестом. Два запуска штатных сборщиков дали одинаковые SHA-256 обоих префабов и меша скалы. [Контрольные суммы](rebuild.sha256) В меше изменился только компонент V первого кольца UV, включая повторённую вершину замыкания.
- `IosBuild.ValidateProject` проверил сохранённые сцены и ссылки. Генератор также пересериализовал служебные поля материалов и сцен; они возвращены к исходным байтам до проверки и финального прогона. Полный экспорт на исходном `main` даёт другие байты для трёх спрайтов торий. Для этого PR используется целевой экспорт `--terrain-only`, который оставляет исходные спрайты и их записи манифеста.
- Static **38/38**, EditMode **1448/1448**, графический PlayMode **178/178**, целевой сценарий **1/1**. В трёх отчётах Unity 0 failed, skipped и inconclusive. Проверка метаданных Unity и `git diff --check` прошли.

## Воспроизведение

```bash
unity_editor=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
results=/tmp/veilward-map59
mkdir -p "$results"

python3 ArtSource/InkAndLanterns/Battlefield/prepare_battlefield_art.py --terrain-only
for method in BattleEnvironmentBuilder.ImportBattlefieldArt BattleSceneBuilder.RebuildBridgeMission BattleSceneBuilder.RebuildObservatoryMission; do
  "$unity_editor" -batchmode -nographics -projectPath "$PWD" -executeMethod "Veilward.Editor.$method" \
    -quit -logFile "$results/$method.log"
done
shasum -a 256 -c Docs/review/MAPS.59/rebuild.sha256
"$unity_editor" -batchmode -nographics -projectPath "$PWD" -executeMethod Veilward.Editor.IosBuild.ValidateProject \
  -quit -logFile "$results/Validate.log"
"$unity_editor" -batchmode -nographics -projectPath "$PWD" -runTests -testPlatform EditMode \
  -testResults "$results/EditMode.xml" -logFile "$results/EditMode.log"
VEILWARD_CAMP_CAPTURE_DIR="$results/campaign" VEILWARD_OBSERVATORY_CAPTURE_DIR="$results/campaign" \
  "$unity_editor" -projectPath "$PWD" -runTests -testPlatform PlayMode -testResults "$results/PlayMode.xml" \
  -logFile "$results/PlayMode.log" -screen-width 1600 -screen-height 900
VEILWARD_MAP59_CAPTURE_DIR="$results/final" VEILWARD_MAP59_VIDEO_DIR="$results/leak-frames" \
  "$unity_editor" -projectPath "$PWD" -runTests -testPlatform PlayMode \
  -testFilter Veilward.Tests.PlayMode.MissionVisualPlayModeTests -testResults "$results/visual-final.xml" \
  -logFile "$results/visual-final.log" -screen-width 1600 -screen-height 900
python3 Scripts/verify_unity_test_results.py "$results/EditMode.xml"
python3 Scripts/verify_unity_test_results.py "$results/PlayMode.xml"
python3 Scripts/verify_unity_test_results.py "$results/visual-final.xml"
./Scripts/run-static-checks.sh
git diff --check
```

`VEILWARD_MAP59_ISOLATE=1` включает ряд кадров изоляции в целевом тесте. Для исходных кадров fixture запускалась на `7da5479` с теми же миссиями, клетками и тиками до добавления проверок новой разметки и отсутствия стрелки.

## NOT VERIFIED / BLOCKED

Финальная приёмка на физическом телефоне, включая реальное касание, звук и производительность, отложена до prerelease QA #53/#54/#55.
