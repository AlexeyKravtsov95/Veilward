# Сквозной прогон кампании

Первый сквозной прогон прошёл после открытия PR #155 на `fd5a120`. Повтор с финальным настилом прошёл 07.12.2026 в 21:17 по Новосибирску. В обоих случаях Unity 6000.3.28f1, целевой PlayMode **1/1**, 0 failed, skipped и inconclusive. Ниже зафиксирован финальный прогон.

С чистого временного профиля тест нажал New Game, затем дважды Next Mission после победы. Расстановка, выбор стихий, Rift Seal и волны прошли через игровые команды и фиксированные тики. Скрипт использовал известные выигрышные маршруты. В «Обсерватории» он вышел в меню в подготовке третьей волны и восстановил сохранение через Continue. В конце тест проверил сохранённую победу, доступность обеих открытых миссий и недоступный Continue после финала.

| Миссия | Волны | Сердце | Золото | Побеждено врагов | Кадр |
| --- | ---: | ---: | ---: | ---: | --- |
| Святилище | 8/8 | 20 HP | 135 | 68 | [Victory](sanctuary-victory.png) |
| Мост между островами | 6/6 | 7 HP | 437 | 46 | [Victory](bridge-victory.png) |
| Обсерватория | 6/6 | 14 HP | 330 | 68 | [Victory](observatory-victory.png) |

[Обсерватория в шестой волне](observatory-wave-6.png) · [Трасса прогона](trace.txt)

```bash
unity_editor=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
results=/tmp/veilward-obs59
mkdir -p "$results"
VEILWARD_FULL_CAMPAIGN_CAPTURE_DIR="$results/campaign-after-pr" \
VEILWARD_OBSERVATORY_CAPTURE_DIR="$results/campaign-detail" \
"$unity_editor" -projectPath "$PWD" -buildTarget iOS -runTests -testPlatform PlayMode \
  -testFilter Veilward.Tests.PlayMode.BridgeMissionPlayModeTests.Campaign_NewGameToObservatoryVictory \
  -testResults "$results/campaign-after-pr.xml" -logFile "$results/campaign-after-pr.log" \
  -screen-width 1600 -screen-height 900
python3 Scripts/verify_unity_test_results.py "$results/campaign-after-pr.xml"
```
