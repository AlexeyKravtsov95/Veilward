# Скорость одной волны и стартовые ОЗ Моста

База — `47669deff5e53e3da011ec4fb55a82d39d211b8b`, merge #179. Код игровой правки — `bad3832`. Контракты SPEED-01…04, TUTORIAL-03…04 и BRIDGE-04 описаны в [регрессиях](../../REGRESSION.md).

## VERIFIED · Unity

macOS, Unity `6000.3.28f1`, Android target. EditMode **1501/1501**, PlayMode **252/252**, без пропущенных, неопределённых и упавших тестов. Статические проверки **38/38**, проверка проекта и `git diff --check` прошли. [EditMode XML](reports/EditMode.xml.gz) · [PlayMode XML](reports/PlayMode.xml.gz).

- В чистом профиле Святилища окно стартовой стихии владеет вводом. После подтверждения Flame штатная кнопка под указателем переключает скорость с ×1 на ×2 до первой волны. В Combat та же кнопка сразу возвращает ×1. Симуляция прошла 29,07 и 59,99 тика за секунду активных кадров при ×1 и ×2 соответственно. После окончания волны HUD показывает ×1. [Подготовка ×1](playmode/01-preparation-x1.webp) · [Подготовка ×2](playmode/02-preparation-x2.webp) · [Бой ×2](playmode/03-combat-x2.webp) · [Бой ×1](playmode/04-combat-x1.webp) · [Конец волны ×1](playmode/05-wave-complete-x1.webp).
- Пауза и потеря фокуса оставляют ×2 для той же волны. Replay на ×1, ×2 и со сменой скорости совпал по состояниям на каждом тике, попаданиям Steam и байтам контрольных точек. В ×2 длительность активных кадров составила ровно половину ×1. Завершающий каст Печати сбрасывает множитель даже при ошибке записи слота. [Трасса ×1](reports/x1.txt) · [Трасса ×2](reports/x2.txt) · [Смена скорости и пауза](reports/switch-pause.txt).
- В тесте BRIDGE-04 штатный сценарий дошёл до подготовки волны 8. Для точного воспроизведения исходных 11 ОЗ через контроллер восстановлен валидный слот подготовки. Затем штатные башни и Печать выиграли волну. «Следующая миссия» и запуск с карты дали по 12 ОЗ в подготовке и на старте волны 1 Моста. Четыре утечки без башен дали 8 ОЗ. Continue восстановил 8 ОЗ с побайтно одинаковым сохранением. [Слот подготовки](reports/sanctuary-w8-preparation.json) · [Победа с 11](playmode/06-sanctuary-victory-11.webp) · [Переход с 12](playmode/07-bridge-next-mission-12.webp) · [Карта с 12](playmode/08-bridge-map-12.webp) · [Continue с 8](playmode/09-bridge-continue-damage.webp).

Сброс скорости выполняется в Presentation сразу при выходе из Combat. Оставшееся время того же кадра учитывается уже на ×1. Старт следующей миссии по-прежнему создаёт чистую симуляцию из конфигурации Моста. Continue берёт контрольную точку текущего боя. Баланс, схема и идентификаторы сохранений сохранились.

## VERIFIED · Android baseline

Honor Pad X8a (`NDL-L09`), Android 16, USB ADB, экран 1920 × 1200. Production APK `0.1.0 (321)`, `IL2CPP/ARM64`, OpenGLES3, исходник `47669de`. SHA-256 APK `7e99b522ddfdb9760cda72dc91ec4c897623ca6c687951adc6251a558b1e01d9`. [Receipt](reports/stock-build.json).

| Действие | HUD и checkpoint | Кадр |
|---|---|---|
| Continue из подготовленного слота Святилища, затем игра волны 8 на устройстве | Победа с 11 ОЗ, 68 побед над врагами, 135 золота | [Victory](android/03-w8-result.webp) |
| Next Mission из окна результата, Flame, Start Wave | Мост 1/6, 12 ОЗ | [Next Mission](android/05-bridge-next-combat.webp) |
| Перезапуск после волны 1 Моста без башен, Continue | Мост 1/6, 8 ОЗ. SHA-256 слота совпал до и после Continue | [Continue](android/07-bridge-continue.webp) |
| Запуск Моста с карты, Flame, Start Wave | Мост 1/6, 12 ОЗ | [Campaign](android/09-bridge-map-combat.webp) |
| Чистый профиль Святилища, Flame, тап по скорости перед волной 1 | Кнопка осталась на ×1, подсказка обучения активна | [Состояние до правки](android/10-stock-tutorial-x1.webp) |

Перенос 11 ОЗ на Мост на базовой сборке не воспроизвёлся. [Снимки checkpoint](reports/stock-checkpoints.txt).

## VERIFIED · Android с правкой

Локальный проверочный APK `0.1.1 (321)`, исходник `bad3832`, SHA-256 `d550ebbbe5e17733a0f733df5db053f4b0f98d04d641d18bcaec8817ea618355`. Тот же versionCode позволяет вернуть базовый APK поверх проверочного. [Receipt](reports/candidate-build.json).

- Чистый профиль Святилища включил ×2 после выбора Flame перед волной 1. После её завершения HUD показал ×1. [Подготовка](android/candidate-w1-prep-x2.webp) · [Бой](android/candidate-w1-combat-x2.webp) · [Сброс](android/candidate-w1-complete-from-x2.webp).
- Два запуска первой волны без башен. От тапа Start Wave до записи WaveComplete прошло 19,917 с на ×1 и 10,154 с на ×2 (1,961 раза). Оба прогона завершились на тике 586 при 15 ОЗ с побайтно совпадающим слотом. [Замеры](reports/candidate-rates.txt).
- Во второй волне переключение на ×1 сработало в бою. После повторного выбора ×2 пауза и Resume сохранили ×2 на волне 2. [Тап ×1](android/candidate-w2-switch-x1.webp) · [Пауза](android/candidate-w2-paused-x2.webp) · [Resume](android/candidate-w2-resume-x2.webp).
- Повторились победа с 11 ОЗ, старт Моста с 12 ОЗ из окна результата и с карты и Continue с 8 ОЗ после утечек. Оба старта Моста в этом прогоне дали побайтно одинаковый слот. [Победа](android/candidate-w8-victory.webp) · [Next Mission](android/candidate-bridge-next.webp) · [Карта](android/candidate-bridge-map.webp) · [Continue](android/candidate-bridge-continue.webp) · [Снимки checkpoint](reports/candidate-checkpoints.txt).

## Воспроизведение

```bash
out="$PWD/TestResults/wave-speed-mission-health"
editor=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
mkdir -p "$out"
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
git diff --check
caffeinate -dis "$editor" -batchmode -nographics -projectPath "$PWD" \
  -buildTarget Android --burst-disable-compilation -runTests -testPlatform EditMode \
  -testResults "$out/EditMode.xml" -logFile "$out/EditMode.log"
caffeinate -dis open -W -a /Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app \
  --env VEILWARD_SPEED_CAPTURE=1 --env "VEILWARD_MISSION_HEALTH_CAPTURE_DIR=$out" \
  --args -projectPath "$PWD" -buildTarget Android --burst-disable-compilation \
  -runTests -testPlatform PlayMode -testResults "$out/PlayModeFinal.xml" \
  -logFile "$out/PlayModeFinal.log" -screen-width 1600 -screen-height 900
python3 Scripts/verify_unity_test_results.py "$out/EditMode.xml"
python3 Scripts/verify_unity_test_results.py "$out/PlayModeFinal.xml"
./Scripts/export-android.py --version 0.1.1 --version-code 321
```

Для Android в отдельном проверочном профиле поместить `sanctuary-w8-preparation.json` в `Application.persistentDataPath` под именем `wave-checkpoint-v1.json`. Выбрать Continue, запустить волну и применить Печать к Стражу в зоне башен. Для проверки холодного Continue остановить процесс через `adb shell am force-stop com.veilward.spiritdefense`, снова открыть приложение и выбрать Continue. APK устанавливался через `adb install -r`, кадры сняты через `adb exec-out screencap -p`.

На устройстве восстановлены исходный APK `0.1.0 (321)` и пять файлов профиля. SHA-256 каждого файла совпал с исходным. Локальная пересериализация Unity после тестов и экспорта исключена из PR.

## NOT VERIFIED / BLOCKED

Победа с 11 ОЗ воспроизведена с подготовки финальной волны. Ход первых семи волн с потерей ровно 9 ОЗ и физический iPhone вне этого прогона.
