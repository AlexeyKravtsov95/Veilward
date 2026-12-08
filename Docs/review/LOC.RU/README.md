# LOC.1 — English / Русский

База `54c688f` из `origin/main`. [Контракт, регрессии и глоссарий](../../LOC1_STRING_TABLE.md).

## VERIFIED

### Кадры после правки по ревью #163

Кнопки «Строить» и «Отмена» получили расширенные области по 78 единиц Canvas. На кадрах видны поля внутри обоих контуров. Минимальный отступ от границы прямоугольника кнопки составил 12,2 единицы для «Строить» и 14,6 для «Отмена». Уведомление «Целей: 1 · −115 ОЗ» занимает одну строку на всех трёх форматах. Ширина строки составила от 119 до 125 единиц при доступных 217.

| Экран | 20:9 · 1600×720 | 16:10 · 1440×900 | 4:3 · 1200×900 |
| --- | --- | --- | --- |
| Карточка башни | [RU до](frames/20x9-ru-tower.webp) · [RU после](layout/20x9-ru-tower.webp) · [EN после](layout/20x9-en-tower.webp) | [RU до](frames/16x10-ru-tower.webp) · [RU после](layout/16x10-ru-tower.webp) · [EN после](layout/16x10-en-tower.webp) | [RU до](frames/4x3-ru-tower.webp) · [RU после](layout/4x3-ru-tower.webp) · [EN после](layout/4x3-en-tower.webp) |
| Уведомление на экране победы | [RU до](frames/20x9-ru-result.webp) · [RU после](layout/20x9-ru-result.webp) · [EN после](layout/20x9-en-result.webp) | [RU до](frames/16x10-ru-result.webp) · [RU после](layout/16x10-ru-result.webp) · [EN после](layout/16x10-en-result.webp) | [RU до](frames/4x3-ru-result.webp) · [RU после](layout/4x3-ru-result.webp) · [EN после](layout/4x3-en-result.webp) |

Повторная съёмка использует штатный `Battle`, выбор Туманной лисицы и тот же сценарий победы. Геометрия обновлена в сцене через Unity Editor и в сборщике `VEILWARD → Rebuild Player UI`. Регрессия PlayMode проверяет 11 единиц Canvas бокового запаса и ширину уведомления для 12 целей и 1440 снятых ОЗ.

Повторные проверки прошли целиком. Static **38/38**, EditMode **1467/1467**, оконный PlayMode **190/190** за 233,17 с, `git diff --check` прошёл. В Unity suites 0 failed, skipped и inconclusive. Использованы команды из раздела ниже с каталогом отчётов `TestResults/LOC.RU.layout` и файлом `PlayMode.xml` для оконного прогона.

### Кадры Unity Play Mode

Unity 6000.3.28f1, macOS 27.0.1 arm64, Apple M4 Pro, Metal. Использованы штатные сцены `MainMenu` и `Battle`, их камера и освещение, изолированные слоты и одинаковые игровые шаги для EN и RU. В бою зафиксирован 60-й тик первой волны. Для результата воспроизведены команды `flame-experienced.commands.json` до победы. Game View отрисован в указанных размерах, PNG сохранены в WebP с `cwebp -q 88` без изменения размеров.

| Экран | 20:9 · 1600×720 | 16:10 · 1440×900 | 4:3 · 1200×900 |
| --- | --- | --- | --- |
| Настройки | [EN](frames/20x9-en-settings.webp) · [RU](frames/20x9-ru-settings.webp) | [EN](frames/16x10-en-settings.webp) · [RU](frames/16x10-ru-settings.webp) | [EN](frames/4x3-en-settings.webp) · [RU](frames/4x3-ru-settings.webp) |
| Кампания с закрытыми миссиями | [EN](frames/20x9-en-campaign.webp) · [RU](frames/20x9-ru-campaign.webp) | [EN](frames/16x10-en-campaign.webp) · [RU](frames/16x10-ru-campaign.webp) | [EN](frames/4x3-en-campaign.webp) · [RU](frames/4x3-ru-campaign.webp) |
| Выбор первой стихии | [EN](frames/20x9-en-elements.webp) · [RU](frames/20x9-ru-elements.webp) | [EN](frames/16x10-en-elements.webp) · [RU](frames/16x10-ru-elements.webp) | [EN](frames/4x3-en-elements.webp) · [RU](frames/4x3-ru-elements.webp) |
| Подсказка лиса | [EN](frames/20x9-en-tutorial.webp) · [RU](frames/20x9-ru-tutorial.webp) | [EN](frames/16x10-en-tutorial.webp) · [RU](frames/16x10-ru-tutorial.webp) | [EN](frames/4x3-en-tutorial.webp) · [RU](frames/4x3-ru-tutorial.webp) |
| Цена и ограничения башни | [EN](frames/20x9-en-tower.webp) · [RU](frames/20x9-ru-tower.webp) | [EN](frames/16x10-en-tower.webp) · [RU](frames/16x10-ru-tower.webp) | [EN](frames/4x3-en-tower.webp) · [RU](frames/4x3-ru-tower.webp) |
| Бой и Печать Разрыва | [EN](frames/20x9-en-combat.webp) · [RU](frames/20x9-ru-combat.webp) | [EN](frames/16x10-en-combat.webp) · [RU](frames/16x10-ru-combat.webp) | [EN](frames/4x3-en-combat.webp) · [RU](frames/4x3-ru-combat.webp) |
| Пауза | [EN](frames/20x9-en-pause.webp) · [RU](frames/20x9-ru-pause.webp) | [EN](frames/16x10-en-pause.webp) · [RU](frames/16x10-ru-pause.webp) | [EN](frames/4x3-en-pause.webp) · [RU](frames/4x3-ru-pause.webp) |
| Справка о реакциях | [EN](frames/20x9-en-reactions.webp) · [RU](frames/20x9-ru-reactions.webp) | [EN](frames/16x10-en-reactions.webp) · [RU](frames/16x10-ru-reactions.webp) | [EN](frames/4x3-en-reactions.webp) · [RU](frames/4x3-ru-reactions.webp) |
| Continue и сообщение сохранения | [EN](frames/20x9-en-checkpoint.webp) · [RU](frames/20x9-ru-checkpoint.webp) | [EN](frames/16x10-en-checkpoint.webp) · [RU](frames/16x10-ru-checkpoint.webp) | [EN](frames/4x3-en-checkpoint.webp) · [RU](frames/4x3-ru-checkpoint.webp) |
| Победа | [EN](frames/20x9-en-result.webp) · [RU](frames/20x9-ru-result.webp) | [EN](frames/16x10-en-result.webp) · [RU](frames/16x10-ru-result.webp) | [EN](frames/4x3-en-result.webp) · [RU](frames/4x3-ru-result.webp) |
| Кампания с открытым Мостом | [EN](frames/20x9-en-unlocked.webp) · [RU](frames/20x9-ru-unlocked.webp) | [EN](frames/16x10-en-unlocked.webp) · [RU](frames/16x10-ru-unlocked.webp) | [EN](frames/4x3-en-unlocked.webp) · [RU](frames/4x3-ru-unlocked.webp) |

На кадрах проверены кириллица, переносы, длинные названия миссий и кнопки. В карточке Туманной лисицы видны цена 110, урон 18, радиус 3 и темп 0,8/с в RU. Победа в обоих языках показывает волну 8 из 8, 68 побеждённых врагов, 20 здоровья Сердца и 135 золота.

Кадры исходного `MainMenu` до добавления переключателя.

| Экран | 20:9 | 16:10 | 4:3 |
| --- | --- | --- | --- |
| Кампания | [EN](baseline/20x9-menu.webp) | [EN](baseline/16x10-menu.webp) | [EN](baseline/4x3-menu.webp) |
| Настройки звука | [EN](baseline/20x9-settings.webp) | [EN](baseline/16x10-settings.webp) | [EN](baseline/4x3-settings.webp) |

Для исходной боевой сцены на 20:9 воспроизведены те же выбор башни и первая волна. [Карточка до правки](baseline/20x9-tower.webp) · [HUD до правки](baseline/20x9-combat.webp).

### Перезапуск и старый checkpoint

После выбора русского языка первый процесс Unity завершён штатно. Второй процесс запустил `Bootstrap` и показал «Продолжить» на русском. В отдельный слот скопирован сохранённый пример формата v1. Кнопка восстановила состояние после первой волны с 20 здоровья Сердца, 135 золотом, 5 побеждёнными врагами и одной башней. `cmp` подтвердил совпадение исходного и прочитанного файлов. [Сохранение v1](../P1.5b/checkpoint-example.json) · [Кампания после запуска](legacy-menu.webp) · [Бой после Continue](legacy-battle.webp).

### Таблицы и сцены

- EN и RU содержат по 225 ключей. Совпадают позиции, форматы и число подстановок, разметка и явные переносы. EditMode проверяет обе десятичные записи, глифы из RU в LegacyRuntime и Cormorant Garamond, а также ключи, привязанные в сценах.
- Язык хранится отдельной настройкой. Тесты с английскими ожиданиями изолируют её на время прогона и восстанавливают прежнее значение. PlayMode проверяет обе кнопки в настройках, обновление заголовков и статуса сохранения, загрузку через `Bootstrap` и проверку ширины коротких кнопок.
- Правки сцен внесены через Unity Editor в существующие объекты. Сохранены 267 исходных локальных ID в `MainMenu` и 939 в `Battle`. Для пересборки UI используется `VEILWARD → Rebuild Player UI`. Статическая проверка покрывает `.meta`, GUID и список пакетов.

### Независимое ревью

GPT-6 проверил `f910ba0`, включая переключение языка, загрузку старого сохранения, ссылки Unity и парные кадры. Блокирующих замечаний по коду нет.

На исходных кадрах ревью отметило тесные поля у кнопок «Строить» и «Отмена» и отдельный перенос числа в уведомлении на экране победы. [Карточка 4:3 до правки](frames/4x3-ru-tower.webp) · [Результат 20:9 до правки](frames/20x9-ru-result.webp).

### Команды и результаты

| Проверка | Результат |
| --- | --- |
| Статические проверки | 38/38, проверка версии, пакетов, `.meta` и GUID прошла |
| EditMode | 1467/1467, 0 failed, skipped и inconclusive |
| PlayMode | 190/190, 0 failed, skipped и inconclusive |
| `git diff --check origin/main` | PASS |

```bash
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
git diff --check origin/main

unity command 'test run' --caller plugin --skill unity-pipeline --timeout 600 \
  --format json -- --mode editor > TestResults/LOC.RU/EditMode.json

unity_editor=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
caffeinate -dis "$unity_editor" -projectPath "$PWD" -runTests -testPlatform PlayMode \
  -testResults "$PWD/TestResults/LOC.RU/PlayMode-retry.xml" \
  -logFile "$PWD/TestResults/LOC.RU/PlayMode-retry.log" -screen-width 1600 -screen-height 900
python3 Scripts/verify_unity_test_results.py TestResults/LOC.RU/PlayMode-retry.xml
```

Полный оконный прогон занял 247,63 с. Первый запуск из открытого Editor дал 189/190 с таймаутом `Vfx1C03`, а batchmode с графикой дал 187/190 на существующих графических сценариях, включая `WaitForEndOfFrame`. Первый оконный прогон дал 189/190 из-за `Disk full` при записи checkpoint. После освобождения места от собственных временных PNG оконный прогон прошёл целиком.

## NOT VERIFIED / BLOCKED

- Читаемость на телефоне и Honor Pad X8a проверяется на этапе prerelease QA. [#53](https://github.com/AlexeyKravtsov95/Veilward/issues/53) · [#55](https://github.com/AlexeyKravtsov95/Veilward/issues/55).
