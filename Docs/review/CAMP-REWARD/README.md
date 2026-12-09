# Первая награда кампании

База `89ba70a`, merge #170. Unity 6000.3.28f1, macOS 27.0.1 (26A434), arm64, Editor с целью iOS и Game View на Metal. [Спецификация и CAMP-02-05/06](../../CAMP_02.md)

## VERIFIED

### Кадры Unity Play Mode

| Формат и язык | Карта при 5 звёздах | Карта при 6 звёздах | Просмотр |
| --- | --- | --- | --- |
| 20:9 EN, 1600×720 | [До](frames/20x9-en-locked.webp) | [После](frames/20x9-en-unlocked.webp) | [Иллюстрация](frames/20x9-en-illustration.webp) |
| 20:9 RU, 1600×720 | [До](frames/20x9-ru-locked.webp) | [После](frames/20x9-ru-unlocked.webp) | [Иллюстрация](frames/20x9-ru-illustration.webp) |
| 16:10 EN, 1600×1000 | [До](frames/16x10-en-locked.webp) | [После](frames/16x10-en-unlocked.webp) | [Иллюстрация](frames/16x10-en-illustration.webp) |
| 16:10 RU, 1600×1000 | [До](frames/16x10-ru-locked.webp) | [После](frames/16x10-ru-unlocked.webp) | [Иллюстрация](frames/16x10-ru-illustration.webp) |

Кадры использовали один изолированный профиль, штатную сцену и камеру. Тест записал 1 звезду для Святилища, 1 для Моста и 3 для Обсерватории v2. На выбранном узле видны 2 звезды v3. После улучшения Моста до 2 карта разрешает просмотр. Все зоны тапа в матрице лежат внутри тестовой safe area. Вставки составляют 5,5% слева и справа, 5% снизу и 2% сверху. Ширина подписей и попадание в кнопки проверены на обоих языках. [Карта на базе #170](../CAMP-MAP/README.md)

Для награды использована иллюстрация прежнего главного меню `MenuBackdrop.jpg`. Просмотр показывает весь спрайт пропорционально, внутри safe area. Пересборка использует `VEILWARD → Rebuild Campaign Menu`, существующий импорт Single Sprite и исходный GUID. [Происхождение](../../../ArtSource/UI/InkAndLanterns/README.md)

### Регрессии

- Чистый профиль показывает 0/6. Нажатие на закрытую награду сохраняет карту открытой. Старый профиль с двумя историческими трёхзвёздочными рекордами открывает иллюстрацию при загрузке меню. Указанные в спецификации максимумы по версиям, прирост на две звезды, равный повтор и исключение экспериментальных рекордов проверены в EditMode.
- В боевом PlayMode-маршруте четыре звезды заданы в двух других миссиях. Победа FLAME на Мосту с 5 ОЗ даёт 1, победа GALE после Retry с 7 ОЗ повышает рекорд до 2 и открывает награду. Следующие худшая победа и поражение сохраняют рекорд. Тест удаляет боевой слот и открывает просмотр после `Bootstrap`. Отдельный процесс Unity повторно читает тот же профиль и открывает иллюстрацию. [Первый процесс](reports/Earn.xml.gz) · [Второй процесс](reports/Restart.xml.gz)
- Открытый просмотр закрывается кнопкой и клавишей Escape с возвратом к выбранному узлу. При временной ошибке записи отметки доступ подтверждает сумма сохранённых рекордов. После восстановления записи отметка переживает удаление слота и смену актуального баланса.

### Результаты

| Проверка | Прошло | Ошибок / пропусков / неопределённых |
| --- | ---: | ---: |
| [Static](reports/Static.txt) | 38/38 | 0 / 0 / 0 |
| [EditMode](reports/EditMode.xml.gz) | 1490/1490 | 0 / 0 / 0 |
| [PlayMode](reports/PlayMode.xml.gz) | 203/203 | 0 / 0 / 0 |
| [Победа и запись](reports/Earn.xml.gz) | 1/1 | 0 / 0 / 0 |
| [Новый процесс с тем же профилем](reports/Restart.xml.gz) | 1/1 | 0 / 0 / 0 |

Unity собрал проект и проверил сериализованные ссылки. Static проверил версию, пакеты, метафайлы, GUID и определения сборок. `git diff --check origin/main` прошёл.

### Команды

```bash
unity_app=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app
editor="$unity_app/Contents/MacOS/Unity"
report="$PWD/TestResults/CampaignStarReward"
mkdir -p "$report"
"$editor" -batchmode -nographics -quit -projectPath "$PWD" -buildTarget iOS \
  -executeMethod Veilward.Editor.BattleSceneBuilder.BuildMainMenu -logFile "$report/SceneBuild.log"
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
"$editor" -batchmode -nographics --burst-disable-compilation -projectPath "$PWD" -buildTarget iOS \
  -runTests -testPlatform EditMode -testResults "$report/EditMode.xml" -logFile "$report/EditMode.log"
run_play() {
  local name="$1" env_assignment="$2"
  shift 2
  caffeinate -dis open -W -a "$unity_app" --env "$env_assignment" \
    --args -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation -runTests -testPlatform PlayMode \
    -testResults "$report/$name.xml" -logFile "$report/$name.log" -screen-width 1600 -screen-height 900 "$@"
  python3 Scripts/verify_unity_test_results.py "$report/$name.xml"
}
run_play PlayMode "VEILWARD_CAMP_REWARD_CAPTURE_DIR=$report/frames"
profile="$(mktemp -d "$report/restart.XXXXXX")"
run_play Earn "VEILWARD_CAMP02_RESTART_ROOT=$profile" \
  -testFilter BridgeMissionPlayModeTests.CampaignRating_RetryImprovesBest_AndWorseRunsPreserveIt
run_play Restart "VEILWARD_CAMP02_RESTART_ROOT=$profile" \
  -testFilter BridgeMissionPlayModeTests.CampaignRating_BootstrapReadsBestFromDisk
python3 Scripts/verify_unity_test_results.py "$report/EditMode.xml"
git diff --check origin/main
```

Кадры PNG перекодированы командой `cwebp -q 92 -m 6`. Команда пересборки обновляет локальные Unity fileID. В diff сохранены существующие ID и ссылки сцены, добавлено только новое дерево элементов и его привязки.

## NOT VERIFIED / BLOCKED

Финальное дизайн-ревью и проверка на физических устройствах выполняются в общей prerelease QA. [#53](https://github.com/AlexeyKravtsov95/Veilward/issues/53) · [#54](https://github.com/AlexeyKravtsov95/Veilward/issues/54) · [#55](https://github.com/AlexeyKravtsov95/Veilward/issues/55)
