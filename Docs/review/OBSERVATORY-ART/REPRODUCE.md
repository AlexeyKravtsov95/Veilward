# Повторение проверки

Один рабочий каталог. Сначала проверить git status и отсутствие другого открытого редактора. Команды для macOS, из корня проекта в Bash. В исходном прогоне использован каталог /tmp/veilward-obs-1212. Для повтора выделить новый каталог. Unity 6000.3.28f1, iOS как активная платформа, Metal и Mobile_RPAsset. Графические PlayMode требуют активного сеанса macOS. Никаких signing-данных и сборки игрока.

```bash
set -eu
d=$(mktemp -d)
editor=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
run_unity() {
  local id=$1
  shift
  caffeinate -dis "$editor" -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation -logFile "$d/$id.log" "$@"
}
edit_suite() {
  local id=$1
  shift
  run_unity "$id" -batchmode -nographics -runTests -testPlatform EditMode -testResults "$d/$id.xml" "$@"
}
play_suite() {
  local id=$1
  shift
  run_unity "$id" -runTests -testPlatform PlayMode -screen-width 1600 -screen-height 900 -testResults "$d/$id.xml" "$@"
}
capture_taps() {
  VEILWARD_OBSERVATORY_CELLS="$d/$1" play_suite "$1" -testFilter ObservatoryHeartArmillaryPlayModeTests.Observatory_TouchBuild
}
capture_battle() {
  VEILWARD_OBSERVATORY_HEART_CAPTURE_DIR="$d/$1" VEILWARD_OBSERVATORY_HEART_CAPTURE_PROFILES=1 \
    play_suite "$1" -testFilter ObservatoryHeartArmillaryPlayModeTests.Observatory_MapToBattle
}
files=(Assets/_Game/Prefabs/Battlefield/P_Environment_Observatory.prefab
       Assets/_Game/Art/Models/Battlefield/Observatory{Route,Inlay}.asset
       Assets/_Game/Art/Materials/Battlefield/MAT_Observatory_{Sky,Inlay,Island,Road,Rift}.mat
       Assets/_Game/Art/Sprites/Battlefield/Observatory{ToriiBack,ToriiFront,Veil,Rotunda}.png.meta
       Assets/_Game/Art/Textures/Battlefield/Observatory{Inlay,Island,Sky}.png.meta)
for pass in 1 2; do
  run_unity "Rebuild-$pass" -batchmode -nographics -quit -executeMethod Veilward.Editor.BattleSceneBuilder.RebuildObservatoryMission
  shasum -a 256 "${files[@]}" > "$d/round-$pass.sha256"
done
diff -u "$d/round-1.sha256" "$d/round-2.sha256"
run_unity Validate -batchmode -nographics -quit -executeMethod Veilward.Editor.IosBuild.ValidateProject
edit_suite Focused -testFilter 'BattlefieldHybridEditModeTests;ObservatoryMissionTests'
capture_taps AfterTaps
VEILWARD_OBSERVATORY_SWARM_CLIP="$d/clip" capture_battle After
ffmpeg -v error -framerate 15 -i "$d/clip/frame-%03d.png" -c:v libx264 -crf 16 -pix_fmt yuv420p -movflags +faststart "$d/swarm.mp4"
play_suite Gate -testFilter ObservatoryMissionPlayModeTests.RouteThroughGateAndLegalCells_MatchRenderedMap
play_suite Gale -testFilter GaleModelPlayModeTests.Ar1b04
play_suite PlayMode
edit_suite EditMode
python3 Scripts/verify_unity_test_results.py "$d"
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
git diff --check
```

Первая съёмка подготовки и волны прошла до изменения префаба. Для парного контроля перед пересборками в этом же checkout временно подставлены байты исходного P_Environment_Observatory.prefab из `git show 4d9c05b:Assets/_Game/Prefabs/Battlefield/P_Environment_Observatory.prefab` и только прежнее тело AssertObservatoryArmillaryState из того же коммита. На момент этой контрольной съёмки проверки AssertRiftFollowsBattleClock ещё не было. При повторении старого контроля использовать съёмочный тест из 9cbd9da с той же подстановкой тела метода. Новая проверка ожидает спрайт, которого в базе нет. Те же команды `capture_taps before-taps` и `capture_battle baseline`, затем возврат обоих рабочих файлов из сохранённых байтов через EXIT trap. Генератор для контроля не вызывался. Все слоты создаются в новых временных профилях. Для повтора на чистой ветке сохранить эти два файла до подстановки. Не подменять при наличии чужих изменений.

Тесты полного EditMode сами вызывают BattleSceneBuilder.Build. При сравнении рабочего каталога проверять отдельно автосериализацию URP, общих материалов, сцен и двух служебных префабов. В данном прогоне перед каждым этапом фиксировалось исходное состояние, после выхода Unity проверены изменения и возвращены только побочные правки редактора. Для проверки готового коммита применить `git diff --check 4d9c05b HEAD` и `shasum -a 256 -c Docs/review/OBSERVATORY-ART/round-2.sha256`.

Кадры сняты через CampaignMenuTestUi.Capture в Play Mode. JPEG полных планов получены из PNG через ffmpeg с `-q:v 2 -pix_fmt yuvj444p`. В comparison-01/02 только левый концепт приведён к ширине 1600 с сохранением пропорций и добавлением полей. Правый кадр 1600×1000 не обрезан. Ограничения монтажа указаны в [отчёте](README.md).

Отдельная проверка приложенных отчётов из корня проекта после распаковки в новый каталог.

```bash
report_dir=$(mktemp -d)
for f in Docs/review/OBSERVATORY-ART/tests/*.xml.gz; do
  gzip -dc "$f" > "$report_dir/$(basename "$f" .gz)"
done
python3 Scripts/verify_unity_test_results.py "$report_dir"
```

## Сравнение коррекции OBS-10

Две игровые колонки в detail-review.png получены из штатной подготовки при 1600×1000. Первая версия PR снята на 9b113dd, новая — после повторных пересборок. Из каждого кадра взяты участки 320×320 в координатах (1120,128) и (172,412) от левого верхнего угла. Для левой колонки из концепта 01 взяты такие же участки (1260,0) и (140,338). Монтаж целиком увеличен в 1,5 раза. В 20x9/detail-review.png сопоставлены вырезки 252×240 без увеличения. В portal-review.png одинаково кадрированные моменты первой волны. В portal-review.mp4 — одна и та же область двух роликов Play Mode на пятой волне.

```bash
git show 9b113dd:Docs/review/OBSERVATORY-ART/swarm.mp4 > "$d/first.mp4"
ffmpeg -v error -i "$d/first.mp4" -i "$d/swarm.mp4" -filter_complex \
  "[0:v]crop=360:304:214:414[l];[1:v]crop=360:304:214:414[r];[l][r]hstack,scale=1080:456:flags=lanczos" \
  -c:v libx264 -threads 2 -crf 15 -pix_fmt yuv420p -movflags +faststart "$d/portal-review.mp4"
```

## Сравнение коррекции OBS-11

Материал слева записан в Play Mode на `9cbd9da`, справа — в том же сценарии после двух пересборок. В lightning.png из двух PNG подготовки 1600×1000 взяты области 188×268 от (232,434), из двух PNG 1600×720 — 148×268 от (382,282). Координаты отсчитываются от левого верхнего угла. Вся полоса увеличена вдвое. В lightning.mp4 — одинаковые участки полных записей пятой волны.

```bash
git show 9cbd9da:Docs/review/OBSERVATORY-ART/swarm.mp4 > "$d/previous.mp4"
ffmpeg -v error -i "$d/previous.mp4" -i "$d/swarm.mp4" -filter_complex \
  "[0:v]crop=232:252:238:442[l];[1:v]crop=232:252:238:442[r];[l][r]hstack,scale=928:504:flags=lanczos" \
  -c:v libx264 -threads 2 -crf 14 -pix_fmt yuv420p -movflags +faststart "$d/lightning.mp4"
```

Контроль альфы в BattlefieldHybridEditModeTests.ObservatoryRift_CoversBothPostsAndSillAndKeepsLightningLocal использует билинейную выборку. Для дополнительного замера без Unity на тех же трёх отрезках взят ближайший пиксель PNG 846×1860. Для координат (x, y) в плоскости Billboard вычислить u = pivotX + x / width, v = pivotY + y / height. Индексы от верхнего левого угла — floor(846 u), floor(1860 (1 − v)). Старые параметры (0.517, 0.168, 0.465, 1.50), новые (0.497, 0.210, 0.49, 1.745).

## Сравнение коррекции OBS-12

Левая сторона — префаб `41f6452` до изменения геометрии. Для съёмки изменялся только тест расстановки, чтобы первыми строились четыре башни на террасе. Контрольная команда `capture_taps InlayBefore` предшествовала запуску генератора. Для повтора контроля в чистом checkout сохранить текущие байты префаба, подставить только `git show 41f6452:Assets/_Game/Prefabs/Battlefield/P_Environment_Observatory.prefab`, запустить эту же команду с текущим тестом и вернуть сохранённые байты при выходе. Не переключать ветку, не менять сцену или камеру. Правая сторона снята командой `capture_taps AfterTaps` после двух пересборок. На обоих этапах один порядок расстановки, первая подготовка пятой волны в тестовом слоте и 0, 4, затем 15 башен Пламени.

В каждом полном сравнении два игровых PNG соединены по горизонтали без изменения размера. В terrace-review.png вырезки в исходных пикселях идут сверху вниз в том же порядке.

```bash
for a in 20x9 16x10; do
  mkdir -p "$d/pairs/$a"
  cmp "$d/InlayBefore/$a/cells.csv" "$d/AfterTaps/$a/cells.csv"
  for label in terrace-empty terrace-four all-cells; do
    ffmpeg -v error -i "$d/InlayBefore/$a/$label.png" -i "$d/AfterTaps/$a/$label.png" -filter_complex hstack -frames:v 1 -q:v 2 -pix_fmt yuvj444p "$d/pairs/$a/compare-$label.jpg"
  done
  rect=532:248:580:364
  if [[ $a == 20x9 ]]; then rect=400:186:634:268; fi
  for id in InlayBefore AfterTaps; do
    dir="$d/$id/$a"
    ffmpeg -v error -i "$dir/terrace-empty.png" -i "$dir/terrace-four.png" -i "$dir/all-cells.png" -filter_complex "[0:v]crop=$rect[x];[1:v]crop=$rect[y];[2:v]crop=$rect[z];[x][y][z]vstack=inputs=3" "$d/$id-$a.png"
  done
  ffmpeg -v error -i "$d/InlayBefore-$a.png" -i "$d/AfterTaps-$a.png" -filter_complex hstack "$d/pairs/$a/terrace-review.png"
done
```

В Focused.xml и EditMode.xml найти `StarTerrace_OpaqueStoneUnderEntireFoundation` и `StarTerrace_GoldRimClearsInnerBendByFourthFoundation`. Первый тест выводит число проб, минимум альфы и число выходов за камень для каждой клетки. Второй сравнивает проекции камня и дороги в прямоугольнике X от 2,26 до 2,52 и Z от −1,52 до −1,26 с шагом 0,001. Он учитывает разность высот поверхностей и направление ортографической камеры. Для обоих слоёв порог на повороте 0,5.
