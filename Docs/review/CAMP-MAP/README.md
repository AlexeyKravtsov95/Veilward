# Приёмка главного меню и карты кампании

База — `646f390`, merge #169. Unity 6000.3.28f1, macOS arm64, Editor с целью iOS, Game View на Metal. Для кадров используется изолированный профиль с действующим чекпойнтом старого Святилища, результатами 3 и 2 звезды и закрытой Обсерваторией. Выбран Мост. Исторический результат Обсерватории отделён по версии.

## Кадры Unity Play Mode

| Формат и язык | Предыдущее меню CAMP-02 | Новое меню | Карта |
| --- | --- | --- | --- |
| 20:9 EN, 1600×720 | [До](../CAMP-02/frames/20x9-en-campaign.webp) | [После](frames/20x9-en-menu.webp) | [Карта](frames/20x9-en-map.webp) |
| 20:9 RU, 1600×720 | [До](../CAMP-02/frames/20x9-ru-campaign.webp) | [После](frames/20x9-ru-menu.webp) | [Карта](frames/20x9-ru-map.webp) |
| 16:10 EN, 1600×1000 | [До](../CAMP-02/frames/16x10-en-campaign.webp) | [После](frames/16x10-en-menu.webp) | [Карта](frames/16x10-en-map.webp) |
| 16:10 RU, 1600×1000 | [До](../CAMP-02/frames/16x10-ru-campaign.webp) | [После](frames/16x10-ru-menu.webp) | [Карта](frames/16x10-ru-map.webp) |

Кадры «До» используют профиль CAMP-02. Сравнение показывает размещение элементов и переход от списка миссий к карте. Новые кадры сохраняют утверждённые места основных действий, маршрут на трёх островах и панель выбранного узла. Замок, заполненные и пустая звезда, выделение Моста и полное название видны на обоих форматах. [Концепт](https://chatgpt.com/library?file_id=libfile_9ebb45eb8f10819199e8fd418f26446e&account_id=personal)

## VERIFIED

- Чистый профиль показывает 0/9, отключённое «Продолжить», доступное Святилище и два замка. Регрессия нажимает кнопку «Назад» и подаёт событие Input System `Escape`.
- Профиль с результатами показывает 5/9. Исторический рекорд исключён из актуальной оценки. Вход на карту, выбор Моста и возврат оставляют основной и резервный файлы чекпойнта побайтно прежними. «Продолжить» восстанавливает `eight-wave-v1` с исходными правилами.
- Выбор Обсерватории обновляет название и рекорд. «Начать» запускает `observatory-v3`, рекорд сохраняется при повторном забеге. Защита от второй команды проверена повторным вызовом.
- Все зоны тапа в матрице лежат внутри тестовой safe area. Вставки составляют 5,5% слева и справа, 5% снизу и 2% сверху. Минимальный размер — 44 единицы Canvas. Есть GraphicRaycaster-проверки около края кнопки «Кампания» и узла Моста. Полная ширина подписей проверяется на EN/RU.
- Static **38/38**, EditMode **1488/1488**, PlayMode **201/201**, `git diff --check origin/main`. [Static](reports/Static.txt) · [EditMode XML](reports/EditMode.xml.gz) · [PlayMode XML](reports/PlayMode.xml.gz)

Полный графический PlayMode и кадры сняты на `db7375c`. После независимого ревью команда пересборки в Editor использует штатный диалог сохранения сцен. Static и EditMode повторены после этой редакторской правки. Игровые исходники и сцена использованы из проверенной ревизии.

## Команды

```bash
unity_app=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app
editor="$unity_app/Contents/MacOS/Unity"
report="$PWD/TestResults/CampaignMap"
mkdir -p "$report"
"$editor" -batchmode -nographics -quit -projectPath "$PWD" \
  -executeMethod Veilward.Editor.BattleSceneBuilder.BuildMainMenu -logFile "$report/SceneBuild.log"
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
"$editor" -batchmode -nographics --burst-disable-compilation -projectPath "$PWD" -buildTarget iOS \
  -runTests -testPlatform EditMode -testResults "$report/EditMode.xml" -logFile "$report/EditMode.log"
caffeinate -dis open -W -a "$unity_app" --env "VEILWARD_CAMP_MAP_CAPTURE_DIR=$report/final-frames" \
  --args -projectPath "$PWD" -buildTarget iOS -runTests -testPlatform PlayMode \
  -testResults "$report/PlayMode.xml" -logFile "$report/PlayMode.log" -screen-width 1600 -screen-height 900
python3 Scripts/verify_unity_test_results.py "$report/EditMode.xml"
python3 Scripts/verify_unity_test_results.py "$report/PlayMode.xml"
git diff --check origin/main
```

Команда графического запуска с `-testFilter CampaignMapPlayModeTests` повторяет только сценарии карты и съёмку матрицы. Кадры WebP экспортированы из PNG Game View командой `cwebp -q 92 -m 6`. Происхождение и импорт фонов описаны рядом с исходниками интерфейса. [Арт и импорт](../../../ArtSource/UI/InkAndLanterns/README.md)

## NOT VERIFIED / BLOCKED

Жест от края экрана на текущей Android APK и физические устройства остаются открытыми. В Play Mode подтверждён маршрут сообщения `Escape`. Доставка Android Back в этот сигнал ранее проверена на Pixel 9a. Для отдельной Android-сборки на рабочем томе было менее 1 ГиБ. [Результаты ANDROID.2](../../ANDROID2_DEVICE_COMPATIBILITY.md)
