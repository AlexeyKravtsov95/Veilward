# «Сад ветров» · приёмка миссии 4

База `2c09db0`, merge #171. Unity 6000.3.28f1, macOS 27.0.1 (26A434), arm64, Apple M4 Pro, iOS в Editor, Game View на Metal. [Спецификация WG-01–04](../../WIND_GARDEN.md)

## VERIFIED

### Unity Play Mode

| Проверка | Кадры |
| --- | --- |
| Карта, 20:9 | [EN](frames/20x9-en-map.webp) · [RU](frames/20x9-ru-map.webp) |
| Карта, 16:10 | [EN](frames/16x10-en-map.webp) · [RU](frames/16x10-ru-map.webp) |
| Штатная камера сада | [Подготовка](frames/battle-preparation.webp) · [Строительство](frames/battle-building.webp) · [Плотная пятая волна](frames/battle-dense-wave.webp) |
| Крупные планы | [Тень у ворот](frames/battle-gate.webp) · [Стык дороги](frames/battle-road-joint.webp) · [Кромка травы](frames/battle-grass-edge.webp) |
| Результаты | [Прямая](frames/battle-straight-victory.webp) · [Поворот](frames/battle-bend-victory.webp) |

На карте выбран Сад. Профиль хранит 3 звезды за Обсерваторию v2, 2 за v3 и 3 за Святилище. На узлах видны 5 звёзд, в общем зачёте 6 из 12. Зоны тапа прошли проверку на обоих языках и форматах с тестовыми вставками safe area. [Сопоставимые кадры карты из #171](../CAMP-REWARD/README.md)

Кадр строительства показывает выбранную площадку и контекстную разметку свободных клеток. Play Mode подтвердил 12 меток после размещения двух башен и выбора площадки, поверхность под центрами всех площадок, прохождение центра маршрута по кладке и совмещение порога с воротами. Плотная волна показывает два типа Теней и работу башен на повороте. Боевые кадры сняты в 1637×913. Крупные планы вырезаны из кадров штатной камеры в исходном масштабе. Верхнее кольцо скалы совпадает с краем плато, масштабирование острова сохраняет существующие UV. Ступени Сердца обращены к дороге.

Штатный сборщик `VEILWARD → Rebuild Wind Garden Mission` строит кладку из точек маршрута `WindGarden.asset` и связывает префаб с боевой сценой. Ландшафт, растения, ворота и Сердце взяты из действующего набора проекта. Карта кампании использует прежнюю иллюстрацию. [Происхождение боевых ассетов](../../../ArtSource/InkAndLanterns/Battlefield/PROVENANCE.md) · [Принятый переход травы в скалу](../MAPS.59/rim/README.md)

### Два прохождения

Оба маршрута начинают с 245 золота, 14 ОЗ и Flame. Координаты обозначают клетки на карте. После третьей волны прямая выбирает Stone, поворот — Tide.

| Волна | Прямая | Поворот |
| --- | --- | --- |
| 1 | Flame (−3, 0) до L2 и Flame (−1, 0) | Flame (4, 0) и (4, 1) |
| 2 | Flame (−5, −2) | Flame (3, 1) |
| 3 | Flame (−1, −2) | Flame (2, 0) |
| 4 | Stone (1, −2) и (2, 0) | Tide (3, 0) и Steam (3, 3) |
| 5 | Flame (−3, −2) | Steam (5, 3) |
| 6 | Stone (3, 0), Flame (−5, 0), Flame (−5, −2) до L2 | Steam (0, 1) |

На прямой Rift Seal применяется в волнах 4–6 на первом тике от 260 с готовой печатью и бронированной Тенью на прямом участке. Цель — самая продвинувшаяся из таких Теней. Получились тики 260, 393 и 260. Поворот использует Wet и групповые попадания Steam. Победа на прямой оставила 13 ОЗ из 14, на повороте — 10. Оба результата получили по две звезды. [Утечки, здоровье, тики, золото и контроль печати по волнам](runs.txt)

### Профили и проверки

- **Чистый профиль.** Сад закрыт до победы в Обсерватории. Тест проходит Святилище, Мост и Обсерваторию и нажимает «Следующая миссия». Сад открывает первую волну с `wind-garden-v1`.
- **Старый профиль.** Прямое чтение записи `observatory-v2` открывает Сад. Актуальный рекорд Обсерватории остаётся отдельным, ранее выданная иллюстрация доступна. Тесты запускают Сад с карты, выигрывают, проверяют начисление и начинают Retry с волны 1. Старые чекпойнты Святилища, Моста и Обсерватории покрыты полными наборами тестов.
- **Победа до CAMP-02.** Четыре сценария импортируют результат Обсерватории v1 и v2 из основного и резервного слотов Victory. При временной ошибке записи кнопка повтора доступна, а основной и резервный слоты сохраняют байты. После записи результат остаётся у исходной версии. Если в основном слоте есть подготовка, Continue сохраняет её приоритет.
- **Новый процесс.** После сохранения второй волны редактор закрывается. Отдельный процесс загружает тот же профиль через Bootstrap и кнопку Continue. Проверяются точный ID, две башни, здоровье, золото и исходные байты чекпойнта.

| Проверка | Прошло | Ошибок / пропусков / неопределённых |
| --- | ---: | ---: |
| [Static](reports/Static.txt) | 38/38 | 0 / 0 / 0 |
| [EditMode](reports/EditMode.xml.gz) | 1493/1493 | 0 / 0 / 0 |
| [PlayMode](reports/PlayMode.xml.gz) | 214/214 | 0 / 0 / 0 |
| [Старые слоты Victory](reports/LegacyVictory.xml.gz) | 4/4 | 0 / 0 / 0 |
| [Запись](reports/Write.xml.gz) | 1/1 | 0 / 0 / 0 |
| [Новый процесс](reports/Restart.xml.gz) | 1/1 | 0 / 0 / 0 |

Повторная сборка дала те же байты сцены, префаба, меша дороги и метафайлов. [Контрольные суммы](rebuild.sha256)

Unity собрал код и проверил сериализованные ссылки через `IosBuild.ValidateProject`. Проверки метафайлов, GUID, версий пакетов и `git diff --check` прошли. После EditMode восстановлена посторонняя сериализация, которую записал штатный тест пересборки. Play Mode выполнен с итоговыми ссылками и конфигурацией.

### Команды

```bash
unity_app=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app
editor="$unity_app/Contents/MacOS/Unity"
results="$PWD/TestResults/wind-garden"
mkdir -p "$results"

"$editor" -batchmode -quit -projectPath "$PWD" -buildTarget iOS \
  -executeMethod Veilward.Editor.BattleSceneBuilder.RebuildWindGardenMission -logFile "$results/rebuild-battle.log"
"$editor" -batchmode -quit -projectPath "$PWD" -buildTarget iOS \
  -executeMethod Veilward.Editor.BattleSceneBuilder.RebuildCampaignMenu -logFile "$results/rebuild-menu.log"
"$editor" -batchmode -nographics -quit -projectPath "$PWD" -buildTarget iOS \
  -executeMethod Veilward.Editor.IosBuild.ValidateProject -logFile "$results/Validate.log"
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
"$editor" -batchmode -nographics -projectPath "$PWD" -buildTarget iOS \
  -runTests -testPlatform EditMode -testResults "$results/EditMode.xml" -logFile "$results/EditMode.log"
python3 Scripts/verify_unity_test_results.py "$results/EditMode.xml"

run_play() {
  local name="$1" env_assignment="$2"
  shift 2
  caffeinate -dis open -W -a "$unity_app" --env "$env_assignment" \
    --args -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation -runTests -testPlatform PlayMode \
    -testResults "$results/$name.xml" -logFile "$results/$name.log" -screen-width 1600 -screen-height 900 "$@"
  python3 Scripts/verify_unity_test_results.py "$results/$name.xml"
}

run_play PlayMode "VEILWARD_WIND_GARDEN_CAPTURE_DIR=$results/frames"
run_play LegacyVictory "VEILWARD_WIND_GARDEN_CAPTURE_DIR=" \
  -testFilter '.*WindGarden_ImportsVictory.*'
wind_profile="$(mktemp -d "$results/restart.XXXXXX")"
run_play Write "VEILWARD_WIND_GARDEN_RESTART_ROOT=$wind_profile" \
  -testFilter WindGardenMissionPlayModeTests.WindGardenRestart_WriteWaveTwoWithTower
run_play Restart "VEILWARD_WIND_GARDEN_RESTART_ROOT=$wind_profile" \
  -testFilter WindGardenMissionPlayModeTests.WindGardenRestart_ContinueReadsTheExactCheckpoint
git diff --check origin/main
```

Пересборка меню назначает Unity fileID заново. В PR сохранены существующие ID и ссылки, внесены размеры счётчика и новая запись каталога. Кадры PNG перекодированы в WebP командой `cwebp -q 92 -m 6`.

## NOT VERIFIED / BLOCKED

Финальное дизайн-ревью и проверка на физических устройствах входят в общую prerelease QA. [#53](https://github.com/AlexeyKravtsov95/Veilward/issues/53) · [#54](https://github.com/AlexeyKravtsov95/Veilward/issues/54) · [#55](https://github.com/AlexeyKravtsov95/Veilward/issues/55)
