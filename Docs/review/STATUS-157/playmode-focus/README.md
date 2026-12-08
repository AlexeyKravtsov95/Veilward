# PR #160 — зависимость синтетического ввода от фокуса Unity Editor

Сравнение выполнено в одном checkout, на Unity 6000.3.28f1, macOS 27.0.1 arm64, Android Editor target, Metal. База `origin/main` — `248426b70c508007dafd862b1f41626867f020ea`. Предыдущая ревизия PR — `ad1eabde337ea1a572f019df1682739c09b2d66c`. Исправление fixture — `b42388cd4ccef5bc6fea8c2feba405fe4b868cf2`.

## Причина

Сценарии кампании и обучения создавали настоящий виртуальный `Touchscreen`. При стандартном `PointersAndKeyboardsRespectGameViewFocus` активность устройства зависела от Game View. В полных прогонах переключение окна редактора или соседнего приложения могло произойти между загрузкой сцены и имитацией тапа. Отдельный короткий запуск при сохранённом фокусе получал `Began` через игровой `Dynamic` update.

Для контролируемого воспроизведения непосредственно перед первым касанием активировали Scene View и пропускали два кадра. На `main` и в PR трассировка показала `Application.isFocused=False`, `gameHasFocus=False`, `Touchscreen.enabled=False`. В кампании дополнительно сработала штатная пауза. В обучении бой оставался активным, но `Began` не доходил до игровых активных касаний. В обоих случаях падал прежний assertion выбора клетки. На первом этапе исправления оба касания доходили до игры, но проверка `HeartDamage` в кампании ещё падала, так как звуковой владелец отдельно остался в фоне. После моделирования возврата звукового фокуса этот assertion тоже прошёл.

`SyntheticTouchscreen` действует только в PlayMode fixture. Он на время сценария направляет виртуальные события в игровой цикл Editor, ставит в очередь прежние `Began/Ended`, восстанавливает интерактивный бой и звук после внешней потери фокуса и освобождает устройство с восстановлением настроек. 41 существующая строка с assertions в сценарии кампании и 58 в сценариях обучения совпадают с предыдущей ревизией. Производственные скрипты, ассеты, настройки пакетов и тесты паузы не менялись.

## Проверки

| Сценарий | Итог |
| --- | ---: |
| Чистый `main`, полный PlayMode | 184/184 |
| Предыдущий PR с диагностикой, Game View в фокусе | 185/185 |
| Контроль Scene View до исправления на `main` | 0/2 |
| Контроль Scene View до исправления в PR | 0/2 |
| Контроль Scene View после исправления | 2/2 |
| Итоговый PR, полный PlayMode | 185/185 |
| Итоговый PR, полный EditMode | 1464/1464 |
| Итоговый PR, Static и проверки проекта | 38/38 |

Нулевые failed, skipped и inconclusive в полных PASS. Негативные опыты заведомо FAIL, диагностические файлы убраны перед финальными прогонами. [Результаты и SHA отчётов](results.json) · [Фрагменты трассировки](focus-trace.txt).

В исходном PR также был единичный FAIL автономного сценария VFX. Он прошёл изолированно в предыдущей ревизии и в итоговом полном PlayMode. Этот результат отдельно не связывается с потерей синтетических касаний.

## Команды

```sh
out="$PWD/TestResults/Issue160-Debug"
editor=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
mkdir -p "$out"
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
"$editor" -projectPath "$PWD" -buildTarget Android -runTests -testPlatform PlayMode \
  -testResults "$out/fixed-full.xml" -logFile "$out/fixed-full.log"
"$editor" -batchmode -nographics -projectPath "$PWD" -buildTarget Android -runTests \
  -testPlatform EditMode -testResults "$out/fixed-edit.xml" -logFile "$out/fixed-edit.log"
for report in main-full fixed-full fixed-edit; do
  python3 Scripts/verify_unity_test_results.py "$out/$report.xml"
done
git diff --check origin/main HEAD
```

Для контрольных опытов `-testFilter 'CampaignMaps_ShowContextualBuildAndHeartPulse|FlameFirstRun_TriggersSteamAndUnlocksSpeed'`. Временная вставка прямо перед отправкой `Began` до исправления и перед `Tap` в итоговой версии содержала `UnityEditor.EditorWindow.GetWindow<UnityEditor.SceneView>().Focus()` и два `yield return null`. Остальные команды, сценарии и assertions совпадали. Отчёт `main-full.xml` выполнен той же игровой командой из чистого `origin/main`. Пересериализацию штатных Unity ассетов восстановили после каждого прогона.

## NOT VERIFIED / BLOCKED

Физические устройства в этой проверке не использовались. Проверка касается редакторского PlayMode.
