# Рой v2 в кампании «Обсерватории» · #61

База `6b0146b` после #166. Новая кампания использует расписание, маршрут и награды `observatory-swarm-v2` на пятой волне. В ней 18 духов по 44 ОЗ и четыре бронированные Тени. EditMode сравнивает состав и параметры всех шести волн. Спецификация проверок описана в SWARM-03 и SWARM-04. [Регрессии](../../REGRESSION.md#обсерватория)

## VERIFIED

### Кампания и сохранения

| Вход | ID в боевом слоте | ID рекорда после победы |
| --- | --- | --- |
| Карточка «Обсерватории» | `observatory-v3` | `observatory-v3` |
| «Следующая миссия» после победы на Мосту | `observatory-v3` | `observatory-v3` |
| «Повторить» в обычной кампании | `observatory-v3` | `observatory-v3` |
| «Продолжить» перед волной 5 из v1 | `observatory-v1` | `observatory-v1` |
| «Продолжить» перед волной 5 из v2 | `observatory-v2` | `observatory-v2` |

- В одном новом профиле пройдены Святилище, Мост и Обсерватория. После победы в Обсерватории осталось 14 ОЗ Сердца. Игра записала 3 звезды в `campaign-stars-v1-observatory-v3`. Отдельный процесс Unity открыл тот же профиль через Bootstrap. Карточка показала 3 звезды, записи v1 и v2 сохранили контрольные 1 и 2 звезды. [Победа](frames/observatory-v3-victory.webp) · [Карточка после перезапуска](frames/restarted-campaign-menu.webp)
- В отдельных профилях загружены чекпойнты v1 и v2 перед пятой волной с 12 обычными и 4 бронированными Тенями. После «Продолжить» байты исходного чекпойнта совпали. Обе победы принесли по 3 звезды только исходной версии. В каждом профиле контрольная запись соседней версии сохранила 1 звезду, рекорд v3 остался пустым, боевой слот сохранил схему 4.
- Штатная камера на 126-м тике пятой волны с той же расстановкой на террасе показывает плотность духов и читаемость бронированных Теней у ворот. Кадры извлечены из Game View, WebP без потерь, 1637 × 913. [До · v2](frames/observatory-v2-wave-five.webp) · [После · v3](frames/observatory-v3-wave-five.webp)

### Матрица A/B из #166

| Пресет | ID | Тики | Потеря ОЗ | Утечки обычных Теней / духов / бронированных Теней |
| --- | --- | ---: | ---: | ---: |
| `original-single` | `observatory-v2` | 723 | 2 | 2 / 0 / 0 |
| `original-area` | `observatory-v2` | 1219 | 0 | 0 / 0 / 0 |
| `swarm-v1-single` | `observatory-swarm-v1` | 649 | 0 | 0 / 0 / 0 |
| `swarm-v1-area` | `observatory-swarm-v1` | 826 | 0 | 0 / 0 / 0 |
| `swarm-v2-single` | `observatory-swarm-v2` | 699 | 8 | 0 / 8 / 0 |
| `swarm-v2-area` | `observatory-swarm-v2` | 850 | 0 | 0 / 0 / 0 |

Все шесть результатов совпали с #166. В каждой паре тест зафиксировал скорость ×1, сохранение под ID пресета и свой слот. Прогон оставил побайтно прежними слот кампании и слот `observatory-swarm-v1`. Повторный запуск `swarm-v2-single` восстановил исходную подготовку. [Отчёт PlayMode](reports/PlayMode.xml.gz)

### Quality Gates

- Static 38/38. Проверены версия Unity, пакеты, `.meta`, GUID и Assembly Definitions. [Отчёт](reports/Static.txt)
- EditMode 1485/1485, включая REG214, состав и награды волн. [XML](reports/EditMode.xml.gz)
- Графический PlayMode 197/197, включая матрицу A/B и обе победы из старых чекпойнтов. [XML](reports/PlayMode.xml.gz)
- Холодный запуск 1/1 в отдельном процессе Unity. [XML](reports/Restart.xml.gz)
- В трёх Unity-отчётах ноль ошибок, пропусков и неопределённых результатов. Пересериализацию сцен, префабов и материалов, созданную прогонами Unity, отбросили перед проверкой итогового diff.

### Команды

Unity 6000.3.28f1, macOS arm64, активная платформа iOS. EditMode использовал headless, PlayMode использовал Game View. Все процессы Unity запускались последовательно в исходном checkout.

```bash
editor=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
mkdir -p "$PWD/TestResults"
report="$(mktemp -d "$PWD/TestResults/observatory-campaign-swarm.XXXXXX")"
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
VEILWARD_SWARM_CAMPAIGN_RESTART_ROOT="$report/profile" \
  VEILWARD_OBSERVATORY_CAPTURE_DIR="$report/observatory" \
  VEILWARD_FULL_CAMPAIGN_CAPTURE_DIR="$report/campaign" \
  caffeinate -dis "$editor" -projectPath "$PWD" -buildTarget iOS \
  -runTests -testPlatform PlayMode -testResults "$report/PlayMode.xml" \
  -logFile "$report/PlayMode.log" -screen-width 1600 -screen-height 900
VEILWARD_SWARM_CAMPAIGN_REOPEN_ROOT="$report/profile" \
  VEILWARD_FULL_CAMPAIGN_CAPTURE_DIR="$report/campaign" \
  caffeinate -dis "$editor" -projectPath "$PWD" -buildTarget iOS \
  -runTests -testPlatform PlayMode -testFilter CampaignSwarm_BootstrapReadsVictoryRecordFromDisk \
  -testResults "$report/Restart.xml" -logFile "$report/Restart.log" -screen-width 1600 -screen-height 900
"$editor" -batchmode -nographics -projectPath "$PWD" -buildTarget iOS \
  -runTests -testPlatform EditMode -testResults "$report/EditMode.xml" -logFile "$report/EditMode.log"
for suite in EditMode PlayMode Restart; do
  python3 Scripts/verify_unity_test_results.py "$report/$suite.xml"
done
git diff --check origin/main
```

## NOT VERIFIED / BLOCKED

Проверка этой ревизии на физическом устройстве и новый Android APK вне объёма прогона. Матрица в этом отчёте выполнена в Unity Play Mode.
