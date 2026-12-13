# Как повторить проверку Ветряного талисмана

База `d9219a7d` после #192. Контроль `600cfb57` меняет только спецификацию и тест съёмки. Для него [патч](tests/control.patch) переносит из итогового теста выбор момента выхода Тени и Латника из ворот, четвёртую волну Обсерватории и расстановку смешанного залпа. Код атаки в контроле совпадает с базой. Реализация `33b0d5ee`, уточнение только моментов и расстановки для съёмки в PlayMode `350c3f83`.

Использованы один checkout и его Library, Unity 6000.3.28f1 (8f082d2fe476), Metal, iOS target, macOS 27.0.1 arm64, Apple M4 Pro. Вспомогательные команды выполняются в Bash с Python 3.12, clang, Node 24, ffmpeg с libx264 и ffprobe. Контрольные суммы опубликованных медиа проверяются перед пересъёмкой. При новом захвате Editor может дать побайтно другие кадры.

## Порядок запуска

Все Unity runs последовательны. Перед переключением проверить процессы, status и diff. Сохранить посторонние изменения. Для CSV нужен свежий выходной каталог. Вывод рабочей сессии находился в `TestResults/GaleRework`. [Runner](../ART.REWORK.EnemyGrounding/tests/run) запускает batchmode для EditMode и графический Editor для PlayMode с `-buildTarget iOS --burst-disable-compilation`. В контрольном прогоне меняется только fixture, патч снимается обратно после проверки.

```bash
set -eu
git status -sb
ps -axo pid,comm | grep Unity || true
branch=$(git branch --show-current)
d=$(mktemp -d)
e=Docs/review/ART.REWORK.GaleProjectile
shasum -a 256 -c "$e/tests/media.sha256"
cp Docs/review/ART.REWORK.EnemyGrounding/tests/{run,play.sh,audio.c} "$d/"
cp "$e/tests/control.patch" "$d/"
chmod +x "$d"/{run,play.sh}
clang "$d/audio.c" -framework CoreAudio -o "$d/audio"
git switch --detach 600cfb57
git apply "$d/control.patch"
VEILWARD_GALE="$d/Baseline" "$d/run" Baseline play -testFilter GaleProjectilePlayModeTests
git status -sb
ps -axo pid,comm | grep Unity || true
git apply -R "$d/control.patch"
git diff --stat
```

Сверить изменения, оставленные Editor. В этом прогоне Unity обновляла сериализацию Mobile_RPAsset. Полный EditMode пересобрал Battle, MainMenu, Shade, TestTower и восемь материалов. PlayMode обновил 14 материалов Battlefield и GrayboxTower. Только автоматически изменённые, исходно чистые файлы возвращались к исходным байтам. Пакеты и сцены в PR не меняются.

```bash
git switch "$branch"
"$d/run" Roundtrip build Veilward.Editor.GaleProjectileArt.Import
shasum -a 256 -c Docs/review/ART.REWORK.{GaleProjectile,TideProjectile,StoneProjectile,FlameProjectile}/tests/roundtrip.sha256
"$d/run" Focused edit -testFilter 'GaleProjectileTests;BasicProjectileTests;StoneProjectileTests;TideProjectileTests;FlameProjectileTests;EnemyGroundingTests;InkBattleArtTests'
VEILWARD_GALE="$d/After" VEILWARD_GALE_VIDEO=1 "$d/run" After play -testFilter 'GaleProjectilePlayModeTests;BasicProjectilePlayModeTests;StoneProjectilePlayModeTests;TideProjectilePlayModeTests;FoxFirePlayModeTests'
node "$e/media.mjs" "$d"
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
"$d/run" EditMode edit
git diff --stat
ioreg -n Root -d1 | grep IOConsoleUsers
system_profiler SPAudioDataType | grep -B3 'Default Output Device'
"$d/play.sh"
git diff --stat
git diff --check
git diff --check d9219a7d HEAD
```

Для полного PlayMode использованы [наблюдатель сессии](../ART.REWORK.EnemyGrounding/tests/play.sh) и [CoreAudio](../ART.REWORK.EnemyGrounding/tests/audio.c). В интервале NUnit проверяется комбинация `1,1,0,1,1,1`. При старте и выходе Editor возможны нули. Перед упаковкой XML домашний путь заменён на `~`. Проверены исходные XML и распакованные копии.

```bash
reports=$(mktemp -d)
for name in Baseline Focused After EditMode PlayMode; do
  python3 Scripts/verify_unity_test_results.py "$d/$name.xml"
  gzip -dc "$e/tests/$name.xml.gz" > "$reports/$name.xml"
done
python3 Scripts/verify_unity_test_results.py "$reports"
```

## Измерения

- [Сценарии](../../../Assets/_Game/Tests/PlayMode/GaleProjectilePlayModeTests.cs) задают тестовый checkpoint с 1000 золотых. Враги, их движение, выстрелы, реакции и экономика обрабатываются штатным Battle. В эпизоде solo на 40-м тике третьей волны Печать убирает пару Теней до появления Летуна. В lost она убирает цель через 70 мс после выстрела. Для смешанного залпа взята седьмая волна Святилища с двумя выборами после старта.
- Для PNG используются AdvanceFrame, LateUpdate и ScreenCapture.CaptureScreenshotAsTexture. Для видео включён Update с Time.captureFramerate = 60. Запись показывает движение, по ней нельзя судить о частоте кадров устройства.
- Начало координат CSV — левый верхний угол Game View, единица измерения — пиксель. Для наземного врага тест находит рисунок по опоре EnemyRoad в момент атаки, для Летуна по ID. Далее берётся центр того же SpriteRenderer. При смертельном попадании фиксируется поза в начале Death, при потере цели — последний живой центр.
- В старом эффекте центр дуги вычисляется по узлам 0, 4, 8 с полууглом 0,9 радиана. В новом берётся середина диагонали прямоугольника удара с началом UV (0,75, 0) в меше. Для остальных фаз берётся позиция головы. Ошибка измеряет проекцию геометрии, яркость пикселей в неё не входит. [Скрипт](media.mjs) сверяет все кадры по ID, уровням, тикам, координатам тела, живым целям, числу врагов, убийствам, HP Сердца и золоту. Метки ставятся только на копиях.
- Для нагрузки взят один остановленный эпизод Святилища после L3. На фазу пропускаются четыре кадра, следующие десять проб берутся из UnityStats и списка включённых Renderer. В столбцах galeUploads и frame повторяется запись первого кадра фазы. Ноль на контроле означает отсутствие меша Gale, линии обновлялись отдельно.
- CPU и управляемые выделения измерены вокруг Play, Advance и отправки мешей на основном потоке. На цикл приходится залп и 13 шагов по 1/30 с. Десять прогревочных циклов, затем семь серий по 50 циклов. За пределами замера находятся симуляция, GPU, захват и запись CSV. 450 полных записей в серии соответствуют девяти непустым кадрам на залп, включая вылет. Пустая очистка не отправляет геометрию. Память атласа даёт Profiler.GetRuntimeMemorySizeLong в Editor.
