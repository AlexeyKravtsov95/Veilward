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

В разблокированном сеансе macOS полный графический suite прошёл 193/193 за 231,5 с. Ошибок, пропусков и неопределённых результатов нет. Целевой прогон Роя прошёл 1/1 и дал те же три результата, что и полный suite. [Полный XML](reports/PlayMode.xml.gz) · [Целевой XML](reports/Replay.xml.gz)

В предыдущем заблокированном сеансе графический прогон дал 189/193, а те же четыре аудиотеста на чистом `b74f3b8` дали 0/4. На экране блокировки `AudioSettings.dspTime` оставался равен 0 при частоте 48 кГц и выключенном master mute. [Предыдущий XML](reports/PlayMode-locked-session.xml.gz) · [Контроль на main](reports/PlayMode-base-audio.xml.gz) · [Диагностика](reports/AudioDiagnostics.json)

### Android · управляемые сборки

`AndroidBuild.ValidateProject` проверил настройки Android и ссылки сцен. Unity скомпилировала 29 сборок через `PlayerBuildInterface.CompilePlayerScripts` с целью Android и опцией DevelopmentBuild. В результирующей `Veilward.dll` подтверждены строки `veilward_swarm` и `getBooleanExtra` из ветки для плеера Android. [Unity API](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Build.Player.PlayerBuildInterface.CompilePlayerScripts.html)

### APK 0.1.0 (315) и Android 15

Development APK собрана из `aebac46` с ARM64, IL2CPP, OpenGLES3 и локальной debug-подписью. Размер 78 276 429 байт. SHA-256 `62ee25f0ac76c27089b14275de1d6f09ea538c8ede029781739dd233d296855d`. Первый экспорт остановился при копировании символов IL2CPP из-за нехватки места. Повторный экспорт использовал временный RAM-диск для промежуточных файлов Unity и staging. Аудит прошёл до публикации каталога. После переноса APK в `Builds/Android/0.1.0-315/` повторно проверены SHA-256, подпись, ZIP и манифест. Пять файлов служебной сериализации Unity восстановлены из Git. [Квитанция сборки](reports/veilward-android-build.json) · [Аудит APK](reports/apk-audit.json) · [Сериализация Unity](reports/tracked-drift.json)

Проверка выполнена в новом AVD с профилем Pixel 8a, Android 15 (API 35), ARM64, 2400×1080. Для обычной кампании использованы контрольный чекпойнт `observatory-v2` перед пятой волной, обе отметки доступа и заработанный в проверке #164 рекорд Моста 2/3. Чекпойнты для обоих вариантов получены из одинаковых покупок и четырёх штатных волн. Перед запуском пятой волны в обоих сохранениях было 14 ОЗ, 111 золота и семь башен.

1. В обычном запуске отобразились Continue для пятой волны и две звезды Моста. Холодный запуск с `--ez veilward_swarm true` показал «Observatory · Swarm test» и пустой слот. New Game записала `observatory-swarm-v1` в отдельную папку.
2. В эту папку помещён контрольный чекпойнт перед пятой волной. После холодного запуска Continue открыло подготовку к пятой волне. После Start Wave бой на штатной карте завершился без Печати за 787 тиков. Убиты 22 врага, утечек нет, Сердце осталось на 14 ОЗ. Повторный холодный запуск тестового профиля восстановил `Wave cleared` и кнопку `Next Wave`. Байтам завершённого слота соответствует тот же SHA-256.
3. Холодный обычный запуск вновь показал две звезды Моста и Continue. Продолжение вернуло к подготовке пятой волны. Чекпойнт, две отметки доступа и файл звёзд обычной кампании побайтно совпали с файлами до входа в профиль Роя. [Хеши и результат smoke](reports/android315-profile-smoke.json)

| Кадры APK | Подтверждение |
| --- | --- |
| [Первый запуск профиля](frames/android315/swarm-fresh-menu.webp) | Тестовая Обсерватория доступна и слот пуст |
| [Ворота](frames/android315/swarm-gate.webp) · [Бой](frames/android315/swarm-combat.webp) | Духи Роя и бронированные Тени в пятой волне |
| [После перезапуска](frames/android315/swarm-after-restart.webp) | Continue восстановило завершённую волну |
| [Рекорд Моста](frames/android315/ordinary-after.webp) · [Обычное продолжение](frames/android315/ordinary-resume.webp) | Кампания открыла прежний слот |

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
repeat_report="$PWD/TestResults/Swarm315"
mkdir -p "$repeat_report"
caffeinate -dis open -W -a "$unity_app" --args -projectPath "$PWD" -buildTarget iOS \
  -runTests -testPlatform PlayMode -testResults "$repeat_report/PlayMode.xml" \
  -logFile "$repeat_report/PlayMode-retry.log" -screen-width 1600 -screen-height 900
python3 Scripts/verify_unity_test_results.py "$repeat_report/PlayMode.xml"
VEILWARD_OBSERVATORY_CAPTURE_DIR="$report/frames" caffeinate -dis "$editor" -projectPath "$PWD" \
  -buildTarget iOS -runTests -testPlatform PlayMode -testFilter Swarm_WaveFiveMatchedReplaysPreserveCampaignProfile \
  -testResults "$report/replay.xml" -logFile "$report/replay.log" -screen-width 1600 -screen-height 900
for suite in EditMode replay; do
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

Проверка выполнена на эмуляторе, который распаковывал ASTC при отсутствии аппаратной поддержки формата. Физическая приёмка силуэта, производительности и времени кадра относится к prerelease QA. [#53](https://github.com/AlexeyKravtsov95/Veilward/issues/53) · [#54](https://github.com/AlexeyKravtsov95/Veilward/issues/54) · [#55](https://github.com/AlexeyKravtsov95/Veilward/issues/55)
