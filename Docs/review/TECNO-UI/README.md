# Интерфейс боя после плейтеста на TECNO Spark 40

База сравнения `8dc4faad76917821fbaa3766f0ecd1fcaf5e8538`. Проверенный коммит UI `eb4edd992695f9b63daeec641d75d461b88e8425`. Регрессионные сценарии TECNO-UI-01–03 записаны в [REGRESSION.md](../../REGRESSION.md#интерфейс-боя-после-плейтеста-на-tecno-spark-40).

## VERIFIED

| Проверка | До и после в штатной сцене | Состояния в Game View 1600×720 |
| --- | --- | --- |
| Панель строительства | [Сравнение при выборе закрытой Storm](catalog-before-after.png) | [Обычные, выбранные и заблокированные карточки](catalog-1600x720.png) |
| Выбор стихии | [Сравнение при выборе Gale после третьей волны](milestone-before-after.png) | [Flame, Gale, Tide и Stone в обоих диалогах](elements-1600x720.png) |
| HP и статусы | [Одинаковая группа Теней с Wet](hp-before-after.png) | [Полный кадр более плотной группы](hp-dense-1600x720.png) |

Кадры до и после сняты в Unity Play Mode при 1637×913, в `Battle` со штатной камерой. Парные изображения используют одинаковую область кадра. Дополнительные кадры сняты при фиксированном 1600×720. Контроль после шестой волны выполнен автоматическим сценарием.

- В строительстве используются одинаковые геометрия глифов, строка подписи и отступ замка для всех шести кнопок. Цвет, рамка выбора и описание требований сохраняются. Допустимость покупки определяет прежний игровой код.
- Первый и последующие диалоги строятся одним методом uGUI. Иконка и однострочная подпись остаются на месте при подсветке. Проверены открытие обоих порогов, Clear и Unlock.
- Полосы HP размещаются по порядку `EnemyId`, при пересечении сдвигаются вверх и показывают фактическую долю HP. Значки используют позицию размещённой полосы. Сохранилась защита от наложения значков на полосы и друг на друга, поэтому в предельно плотном стеке видны значки со свободным местом. Линии не создаются ни для плотных групп, ни для одиночных врагов. Проверены смещение и восстановление представления.
- Геометрия шаблонов сохранена в `Battle.unity`. Штатная пересборка `VEILWARD → Rebuild Player UI` использует те же методы размещения. Используются исходные глифы и рамки `InkUi.png`, без нового атласа. Проверка обязательных ссылок `Battle` прошла после записи сцены.

## Проверки на коммите UI

Unity 6000.3.28f1, macOS 27.0.1 arm64, Apple M4 Pro, цель Android, графические прогоны на Metal.

```sh
out="$PWD/Builds/TECNO-UI"
editor=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
"$editor" -projectPath "$PWD" -buildTarget Android -runTests -testPlatform PlayMode \
  -testResults "$out/PlayMode-final.xml" -logFile "$out/PlayMode-final.log"
"$editor" -batchmode -nographics -projectPath "$PWD" -buildTarget Android -runTests -testPlatform EditMode \
  -testResults "$out/EditMode-final.xml" -logFile "$out/EditMode-final.log"
python3 Scripts/verify_unity_test_results.py "$out/PlayMode-final.xml"
python3 Scripts/verify_unity_test_results.py "$out/EditMode-final.xml"
git diff --check origin/main HEAD
```

Целевой профиль 1600×720 выставлен в Game View; фильтр PlayMode — `TecnoBattleUiPlayModeTests|Issue135_First|DenseHp_`. Для снимков задан `VEILWARD_TECNO_UI_CAPTURE_DIR`.

| Проверка | Итог | Прошло | Ошибок | Пропущено | Inconclusive |
| --- | --- | ---: | ---: | ---: | ---: |
| Static и проверки проекта | PASS | 38/38 | 0 | 0 | 0 |
| EditMode на итоговом коммите | PASS | 1464/1464 | 0 | 0 | 0 |
| PlayMode Android на итоговом коммите | FAIL | 180/184 | 4 | 0 | 0 |
| Целевой PlayMode 1600×720 | PASS | 5/5 | 0 | 0 | 0 |
| Те же аудиотесты на исходном `main` | FAIL | 0/4 | 4 | 0 | 0 |

Проверенные финальные отчёты Unity относятся к `eb4edd992695f9b63daeec641d75d461b88e8425`. Целевой графический сценарий снят на `bc41dc6` и затем проверен в полном PlayMode. `git diff --check origin/main HEAD` прошёл.

### Результаты аудиопроверок

На исходном `main` `8dc4faa` воспроизвелось 4 из 4 падений итогового полного прогона.

- `And2_03_AudioConfigurationChangeRecoversActivePlaybackAndPreservesPauseAndPrefs` — Active AudioSource must advance playback after Pause -> audio route change -> Resume. Expected: not equal to 0 But was: 0
- `Ar1b03_InterruptedCrossfadeRapidReversalsAndPauseResumePreserveGainContinuity` — Expected: greater than 0 But was: 0
- `Ar1b03_SceneRoutingSingleOwnerCrossfadeAndWaveContinuity` — Building must not restart Combat music. Expected: greater than 0 But was: 0
- `Ar1b04_PauseBackgroundFocusLossTwoXAndResultDucking` — Music must progress at ~1x real time at battle speed ×2 (audio=0.000s, real=0.451s). Expected: in range (0.75,1.25) But was: 0.0f

В первом полном прогоне также падала проверка `UiRework103_CardReopenDoesNotDuplicateActions`, которая ожидала прежний сдвиг подписи. Проверка обновлена под стабильное положение подписи и прошла в последующих прогонах. Повторный запуск полного набора сохранён отдельно от первой попытки.

## Плейтест владельца на TECNO Spark 40

8 декабря 2026 года владелец подтвердил, что все три замечания исправлены в APK `0.1.0` (`versionCode 313`) из PR #156. Исходный коммит APK `bd96cad42a4f9b22a9e77f302b5486f244d2e742`, SHA‑256 `b7e1b103760c091ca1b440798443732f3085f87c373947d510738d0b48220a92`. Сборка установлена через `adb install -r` поверх 312 с сохранением данных приложения.

| Проверка | Результат владельца |
| --- | --- |
| Панель строительства и выравнивание карточек | PASS |
| Выравнивание в окне выбора стихии | PASS |
| Полоски HP и значки статусов без `HP anchor link` | PASS |

## NOT VERIFIED / BLOCKED

Полный PASS PlayMode остаётся открытым из-за четырёх аудиотестов, которые падают и на исходном `main`. Проверки изменённого UI прошли.

Физический iPhone остаётся открытым для общей проверки.
