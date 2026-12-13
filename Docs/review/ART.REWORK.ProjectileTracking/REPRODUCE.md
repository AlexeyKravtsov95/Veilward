# Как повторить сравнение Stone

Один рабочий checkout, тот же Library. macOS 27.0.1 arm64, Apple M4 Pro, Metal, Unity 6000.3.28f1 (8f082d2fe476), активная цель iOS. Для кодирования использованы Node 24, ffmpeg с libx264, ffprobe и cwebp. Все команды из корня проекта в Bash. Проверить состояние checkout и активные процессы перед переключением. Не трогать чужие файлы.

## Исходный контроль

Коммит `c76bdb59` добавляет к merge #189 (`420facc2`) только спецификацию и измерительные тесты. В рабочем прогоне съёмка прошла перед изменением кода. Для воспроизведения на уже готовой ветке можно взять этот коммит в том же checkout.

```bash
set -eu
git status -sb
ps -axo pid,comm | grep Unity || true
branch=$(git branch --show-current)
d=$(mktemp -d)
e=Docs/review/ART.REWORK.ProjectileTracking
cp Docs/review/ART.REWORK.EnemyGrounding/tests/{run,play.sh,audio.c} "$d/"
chmod +x "$d"/{run,play.sh}
clang "$d/audio.c" -framework CoreAudio -o "$d/audio"
git switch --detach c76bdb59
VEILWARD_STONE="$d/Baseline" VEILWARD_STONE_FLYER="$d/Baseline" \
  "$d/run" Baseline play -testFilter 'StoneProjectilePlayModeTests.StoneAttacks;StoneProjectilePlayModeTests.IsolatedFlyer'
git diff --stat
```

После каждой команды Unity сверить побочные изменения сериализации. В этом проходе исходно чистыми были Mobile_RPAsset, материалы Battlefield и серых прототипов, префабы Shade и TestTower, сцены Battle и MainMenu. Восстановлены только изменения, внесённые Editor в эти файлы, без изменения исходных ассетов. CSV съёмки дописываются в конец файла, нужен новый каталог для каждого прогона.

## Проверка изменённого кода

```bash
git switch "$branch"
"$d/run" Focused edit -testFilter 'StoneProjectileTests;BasicProjectileTests;EnemyGroundingTests;InkBattleArtTests'
VEILWARD_STONE="$d/After" VEILWARD_STONE_FLYER="$d/After" VEILWARD_STONE_VIDEO=1 \
  "$d/run" After play -testFilter StoneProjectilePlayModeTests
node "$e/media.mjs" "$d"
shasum -a 256 -c Docs/review/ART.REWORK.StoneProjectile/tests/roundtrip.sha256
```

[Сценарий съёмки](../../../Assets/_Game/Tests/PlayMode/StoneProjectilePlayModeTests.cs) работает в Game View через [графический запуск Editor](../ART.REWORK.EnemyGrounding/tests/run). [Код обработки](media.mjs) сверяет CSV по ключу эпизода и фазы, сравнивает тики, уровни, башни, ID, число врагов, координаты спрайтов, признак живой цели, здоровье базы, золото и убийства. Проверяет кодирование и совпадение всех строк видео с #189. Диагностические отметки добавляются только на увеличенные фрагменты.

## Полные проверки

Для PlayMode нужны разблокированный Mac и активный аудиовыход на протяжении всего набора. [Наблюдатель](../ART.REWORK.EnemyGrounding/tests/play.sh) проверяет состояние консоли и [активность CoreAudio](../ART.REWORK.EnemyGrounding/tests/audio.c) во время работы Unity. Для приёмки все пробы в интервале NUnit должны иметь поля `console,login,locked,alive,deviceRunning,unityOutput` со значениями `1,1,0,1,1,1`. Наличие аудиоустройства само по себе этого не гарантирует.

```bash
ioreg -n Root -d1 | grep IOConsoleUsers
system_profiler SPAudioDataType | grep -B3 'Default Output Device'
"$d/play.sh"
git diff --stat
"$d/run" EditMode edit
git diff --stat
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
python3 Scripts/verify_unity_test_results.py "$d"
git diff --check
git diff --check 420facc2 HEAD
```

Файлы XML приложены в gzip. Для публикации домашний каталог заменён на `~`. Оригиналы остаются локально в TestResults/ProjectileTracking. В свежем каталоге воспроизведения выше лежат только текущие отчёты. В приложенных материалах первый неудачный запуск сохранён как `PlayMode-Locked.xml.gz`. Проверяем его отдельно от текущего набора.

```bash
reports=$(mktemp -d)
mkdir "$reports/current"
for name in Baseline After Focused EditMode PlayMode; do
  gzip -dc "$e/tests/$name.xml.gz" > "$reports/current/$name.xml"
done
python3 Scripts/verify_unity_test_results.py "$reports/current"
gzip -dc "$e/tests/PlayMode-Locked.xml.gz" > "$reports/PlayMode-Locked.xml"
if python3 Scripts/verify_unity_test_results.py "$reports/PlayMode-Locked.xml"; then
  echo "Верификатор ошибочно принял отчёт с четырьмя падениями" >&2
  exit 1
fi
```
