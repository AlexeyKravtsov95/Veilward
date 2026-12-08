# «Рой» в Обсерватории · внутренний плейтест #61

В кандидате изменена волна 5 из 6. Обычная «Обсерватория» продолжает использовать `observatory-v2`, а сохранения с `observatory-v1` по-прежнему восстанавливают свои правила. Кандидат `observatory-swarm-v1` доступен в отдельном профиле development APK. [Спецификация](../../OBSERVATORY_SWARM_PLAYTEST.md) · [Источник спрайтов](../../../ArtSource/InkAndLanterns/Swarm-PROVENANCE.md)

## VERIFIED

### Волна 5 в Play Mode

Исходный и тестовый проход по террасе начаты из одного штатно заработанного чекпойнта с 111 золота и 14 ОЗ. Печать применялась в обоих проходах на тике 126, в точке 4,5 ед. по маршруту от ворот. Для прохода с Ветром, Приливом и цепными ударами выполнена отдельная последовательность покупок без использования Печати с начала миссии. В первом пробном проходе с рассредоточенным Ветром Сердце погибло. Перенос Ветра на площадки, простреливающие два участка дороги, позволил пережить волну.

| Сценарий | Сердце до → после | Потеря ОЗ | Утечки | Врагов одновременно | Убито | Длительность |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Исходная, терраса + Печать | 14 → 14 | 0 | 0 | 11 | 16 | 842 тика |
| «Рой», терраса + Печать | 14 → 14 | 0 | 0 | 16 | 22 | 760 тиков |
| «Рой», Ветер и цепные удары без Печати | 10 → 4 | 6 | 3 бронированные Тени | 16 | 19 | 1280 тиков |

Обе тактики уничтожили всех духов. Замена уплотнила поток и сократила время зачистки на террасе. Во второй расстановке потери пришлись на броню, которая осталась в волне.

### Расстановка от начала миссии

Все покупки в таблице — башни первого уровня. Координаты — клетки сетки симуляции. Четыре центральные клетки находятся на тёмной террасе между двумя участками дороги. После волны 3 в обоих проходах открывается Прилив.

| Подготовка к волне | Терраса + Печать, старт Пламя | Ветер + цепные удары, старт Ветер |
| --- | --- | --- |
| 1 | Пламя `(-1,0)` и `(2,-1)` | Ветер `(-1,0)` и `(2,-1)` |
| 2 | Пламя `(1,0)` | Ветер `(1,0)` |
| 3 | Пламя `(0,-1)` | Ветер `(0,-1)` |
| 4 | Туманная лисица `(-1,2)`, Прилив `(1,2)` | Прилив `(1,2)`, Грозовой карп `(4,0)` |
| 5 | Туманная лисица `(3,2)` | Грозовой карп `(3,2)` |

### Штатная камера

Game View 1637×913, штатные камера, материалы и масштаб. В исходной и новой волнах кадры у ворот сняты на тике 48, а подход к обороне снят на тике 126 до применения Печати. На кадрах у ворот читаются низкий корпус и светлая раздвоенная маска. В плотной группе силуэты местами перекрываются, но отделяются от крупных бронированных Теней.

| Кадр | Исходная волна | Кандидат |
| --- | --- | --- |
| Выход из ворот | [Тени](frames/original-terrace-gate.webp) | [Духи Роя](frames/swarm-terrace-gate.webp) |
| Плотный бой | [Терраса, тик 126](frames/original-terrace-fight.webp) | [Терраса, тик 126](frames/swarm-terrace-fight.webp) · [Печать](frames/swarm-terrace-seal.webp) |
| Цепная тактика | | [Ветер и Прилив](frames/swarm-chain-fight.webp) |

### Static

38/38 тестов скриптов и проверка версии Unity, пакетов, `.meta`, GUID и Assembly Definitions. Повторная растеризация трёх PNG совпала с исходными байтами. [Отчёт](reports/Static.txt)

### EditMode

1483/1483. Ноль ошибок, пропусков и неопределённых результатов. [XML](reports/EditMode.xml.gz)

### PlayMode

Целевой прогон сценария Роя прошёл 1/1. Тот же тест прошёл в полном suite с теми же тремя результатами. [Целевой XML](reports/Replay.xml.gz)

### Android · управляемые сборки

`AndroidBuild.ValidateProject` проверил настройки Android и ссылки сцен. Unity скомпилировала 29 сборок через `PlayerBuildInterface.CompilePlayerScripts` с целью Android и опцией DevelopmentBuild. В результирующей `Veilward.dll` подтверждены строки `veilward_swarm` и `getBooleanExtra` из ветки для плеера Android. [Unity API](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Build.Player.PlayerBuildInterface.CompilePlayerScripts.html)

### Команды проверок

```bash
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
git diff --check origin/main

unity_app=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app
editor="$unity_app/Contents/MacOS/Unity"
report="$PWD/TestResults/Swarm"
mkdir -p "$report"
"$editor" -batchmode -nographics -projectPath "$PWD" -buildTarget iOS \
  -runTests -testPlatform EditMode -testResults "$report/EditMode.xml" -logFile "$report/EditMode.log"
caffeinate -dis open -W -a "$unity_app" --args -projectPath "$PWD" -buildTarget iOS \
  -runTests -testPlatform PlayMode -testResults "$report/PlayMode-final.xml" \
  -logFile "$report/PlayMode-final.log" -screen-width 1600 -screen-height 900
VEILWARD_OBSERVATORY_CAPTURE_DIR="$report/frames" caffeinate -dis "$editor" -projectPath "$PWD" \
  -buildTarget iOS -runTests -testPlatform PlayMode -testFilter Swarm_WaveFiveMatchedReplaysPreserveCampaignProfile \
  -testResults "$report/replay.xml" -logFile "$report/replay.log" -screen-width 1600 -screen-height 900
for suite in EditMode PlayMode-final replay; do
  python3 Scripts/verify_unity_test_results.py "$report/$suite.xml"
done
```

Suite и тесты с кадрами запущены последовательно в одном checkout, Unity 6000.3.28f1 на macOS arm64. После suites восстановлены файлы служебной сериализации Unity и временные сцены, переписанные существующими EditMode-проверками. Оба прогона с кадрами дали одинаковые численные результаты.

## Запуск на тестовой APK

Выполняйте команды из корня проекта. Для проверки существующего слота установите development APK поверх тестовой установки с той же подписью. Кандидат включается при холодном запуске через дополнительный параметр Android. Первый обычный запуск после установки открывает прежнюю кампанию.

```bash
python3 Scripts/export-android.py --version 0.1.0 --version-code 315 --development
adb install -r Builds/Android/0.1.0-315/veilward-0.1.0-vc315.apk
app=com.veilward.spiritdefense
activity="$(adb shell cmd package resolve-activity --brief "$app" | tail -n 1 | tr -d '\r')"
adb shell am force-stop "$app"
adb shell am start -n "$activity" --ez veilward_swarm true
```

1. Выберите «Обсерватория · тест Роя». Миссия доступна сразу в тестовом профиле. Дойдите до пятой волны по таблице. Для чистого сравнения сохраните одинаковую скорость ×1.
2. Запустите волну и проверьте выход мелких духов из ворот. Чтобы продолжить тест после закрытия приложения, сначала вернитесь в меню из безопасной фазы, затем повторите запуск с `--ez veilward_swarm true` и нажмите «Продолжить».
3. Находясь в меню, вернитесь в кампанию холодным запуском без параметра. Проверьте прежние звёзды и «Продолжить» на исходном слоте.

```bash
adb shell am force-stop "$app"
adb shell am start -n "$activity"
```

Чекпойнты, доступ и звёзды тестового профиля лежат в подкаталоге `observatory-swarm-v1` каталога сохранений приложения. У двух версий Обсерватории разные идентификаторы контента. Play Mode проверил их несовместимость между собой, восстановление из тестового чекпойнта и открытие исходной пятой волны со старым рекордом после тестового прохода.

## NOT VERIFIED / BLOCKED

### Полный PlayMode

Полный графический прогон дал 189/193, без пропусков и неопределённых результатов. Четыре аудиотеста не прошли. На чистом `b74f3b8` после #164 в том же сеансе запуск этих четырёх тестов дал 0/4. На экране блокировки macOS `AudioSettings.dspTime` остался равен 0 при частоте 48 кГц и выключенном master mute. [Полный XML](reports/PlayMode.xml.gz) · [Контроль на main](reports/PlayMode-base-audio.xml.gz) · [Диагностика](reports/AudioDiagnostics.json)

Контроль запущен с теми же графическими параметрами и дополнительным фильтром Unity Test Runner `And2_03_AudioConfiguration|Ar1b03_InterruptedCrossfade|Ar1b03_SceneRouting|Ar1b04_PauseBackground`. Для полного PASS нужен прогон в сеансе с работающим аудиовыходом.

### APK и устройство

Тестовая APK 0.1.0 (315) ожидает экспорта. На рабочем томе было около 0,26 ГиБ свободного места, предыдущий экспорт того же проекта занял около 0,7 ГиБ. Установка и проверка Android Intent на Android-устройстве остаются открытыми. Физическая приёмка силуэта и времени кадра относится к prerelease QA. [#53](https://github.com/AlexeyKravtsov95/Veilward/issues/53) · [#54](https://github.com/AlexeyKravtsov95/Veilward/issues/54) · [#55](https://github.com/AlexeyKravtsov95/Veilward/issues/55)
