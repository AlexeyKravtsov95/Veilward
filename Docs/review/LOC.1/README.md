# LOC.1 — проверка английского интерфейса

[Задача #50](https://github.com/AlexeyKravtsov95/Veilward/issues/50) · [Контракт и регрессии](../../LOC1_STRING_TABLE.md)

## VERIFIED

- 193 ключа в одной английской таблице. Проверены уникальность, заполненность, ссылки из контроллеров и сцен, позиции параметров и переносы строк. Подстановки чисел проверены с `ru-RU` на стороне среды выполнения.
- Сравнение сцен с `2f3466c` сохранило 190 существующих Unity-объектов в `MainMenu` и 800 в `Battle` с их file ID. Изменения касаются текста и 29 новых компонентов ссылок на ключи. Компоненты, JSON-ресурс и EditMode-тест имеют Unity-generated `.meta`.
- Сценарий Play Mode начал новую кампанию, открыл выбор стихии, показал реплику лиса и карточку закрытой башни, запустил волну и завершил Sanctuary победой. После возврата в кампанию кнопка Bridge Between Islands стала доступна. Подстановки результата соответствовали состоянию боя. Новый каталог показывал цену 110 gold и требуемую стихию TIDE.
- По ревью инспектор врага снова выводит числовые поля через типизированные `StringBuilder.Append` при обновлении на тике. Текстовые фрагменты берутся из таблицы.
- Static checks **38/38**, проверка проекта, `.meta` и GUID, `git diff --check` прошли. EditMode **1439/1439**, PlayMode **168/168**, прогоны съёмки **1/1** до и после. Во всех итоговых Unity suites 0 failed, skipped и inconclusive.

### Кадры Unity Play Mode

Unity 6000.3.28f1, macOS arm64, Apple M4 Pro, Metal. Оба прогона использовали штатные `MainMenu` и `Battle`, их камеру и освещение, изолированный временный слот и детерминированные шаги симуляции. База — `2f3466c` с тестовым сценарием съёмки. Исходные кадры Game View 1637×913, здесь WebP с `cwebp -q 90`.

| Сценарий | До | После |
| --- | --- | --- |
| Кампания с закрытыми Bridge Between Islands и Observatory | [Кадр](before/01-mission-locked.webp) | [Кадр](after/01-mission-locked.webp) |
| Выбор первой стихии | [Кадр](before/02-element-choice.webp) | [Кадр](after/02-element-choice.webp) |
| Вступительная реплика лиса | [Кадр](before/03-opening-brief.webp) | [Кадр](after/03-opening-brief.webp) |
| Карточка закрытой башни и требуемая стихия | [Кадр](before/04-tower-choice.webp) | [Кадр](after/04-tower-choice.webp) |
| Боевая волна и состояние Rift Seal | [Кадр](before/05-combat.webp) | [Кадр](after/05-combat.webp) |
| Victory, три строки результата и Next Mission | [Кадр](before/06-result.webp) | [Кадр](after/06-result.webp) |
| Кампания после открытия Bridge Between Islands | [Кадр](before/07-mission-unlocked.webp) | [Кадр](after/07-mission-unlocked.webp) |

Кадры закрытой кампании и первого выбора совпали попиксельно. Английская реплика лиса поместилась в две строки. Остальные подписи и переносы проверены визуально при том же размере Game View.

[Короткое видео Play Mode](play-mode.mp4) показывает те же экраны и движение врагов в первой волне. При переходе к Victory пропущены остальные волны. 189 кадров, 12,6 с, 1600×892, H.264, 15 кадров/с. Видео прошло полное декодирование `ffmpeg -xerror`. SHA-256 `1cadc0f487f53e6b5cfb6e28feba39adef12b408f9f09a33824adc6d153667de`.

### Команды

```bash
unity_editor=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
results="$PWD/TestResults/LOC.1/r2"
mkdir -p "$results/after" "$results/video-frames"
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
git diff --check origin/main

VEILWARD_LOC1_CAPTURE_DIR="$results/after" VEILWARD_LOC1_VIDEO_DIR="$results/video-frames" \
  "$unity_editor" -projectPath "$PWD" \
  -runTests -testPlatform PlayMode -testFilter Loc1_CampaignChoiceCombatAndResult \
  -testResults "$results/capture.xml" -logFile "$results/capture.log" -screen-width 1600 -screen-height 900
"$unity_editor" -projectPath "$PWD" -runTests -testPlatform PlayMode \
  -testResults "$results/PlayMode.xml" -logFile "$results/PlayMode.log" -screen-width 1600 -screen-height 900
"$unity_editor" -batchmode -nographics -projectPath "$PWD" -buildTarget iOS \
  -runTests -testPlatform EditMode -testResults "$results/EditMode.xml" -logFile "$results/EditMode.log"
for suite in capture PlayMode EditMode; do
  python3 Scripts/verify_unity_test_results.py "$results/$suite.xml"
done
ffmpeg -nostdin -loglevel error -framerate 15 -start_number 0 \
  -i "$results/video-frames/%03d.png" -vf scale=1600:-2 -an \
  -c:v libx264 -preset fast -crf 20 -pix_fmt yuv420p -movflags +faststart \
  Docs/review/LOC.1/play-mode.mp4
ffmpeg -nostdin -v error -xerror -i Docs/review/LOC.1/play-mode.mp4 -f null -
```

EditMode-сборщики сцен и импорт Unity могут пересериализовать сцены, материалы, префабы и URP asset. Во время проверки использовался локальный архив входных файлов с восстановлением их исходных байтов после запуска.

| XML из `TestResults/LOC.1` | SHA-256 |
| --- | --- |
| `r2/EditMode.xml` | `5bf048e804843c7a51774f1e6763b84922ad03c75362a92393f4634f114f2078` |
| `r2/PlayMode.xml` | `fbf6c04e45326975393130d874c1b0f4bc2e068463747fee123d46ea52699f00` |
| `r2/capture.xml` | `b821322ecbc4dd0876ca2c76256d728f70570ef1fd9456353dc79f6b33860742` |
| `before.xml` | `2e6289f5e1bd956b6246089d3e49b1500de1e61247fbbfb365d84cb2d7f7a72c` |

## NOT VERIFIED / BLOCKED

Ширина строк и наличие глифов на физических устройствах отложены до [#53](https://github.com/AlexeyKravtsov95/Veilward/issues/53) и [#55](https://github.com/AlexeyKravtsov95/Veilward/issues/55). Прогоны подтверждают Unity Editor. Русская таблица и переключение языка потребуют согласованных текстов и проверки устройства.
