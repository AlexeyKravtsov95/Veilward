# HYBRID.1 · Проверка эволюции

База #193, `fae2a819`. [Контракт и сценарии](../../HYBRID_1.md) · [Баланс до и после, составы и кампания](BALANCE.md) · [Видео Steam](evolution.mp4)

**Обновление PR #194.** [Проверки P2.1 и P2.2, формулы, кадры и видео](P2/README.md) · [Результаты 36 переносов](BALANCE.md#p21--перенос-одной-башни). Ниже сохранены исходные материалы на `07ddbced` для сравнения.

## VERIFIED

| Проверка | Результат | Отчёт |
|---|---|---|
| Святилище до изменения правил | 1/1, 128 симуляций | [XML](tests/V4.xml.gz) · [CSV](baseline.csv) |
| Панель до изменений | 1/1 | [XML](tests/Before.xml.gz) |
| Каталог, эволюция, запись слота, победы, обучение и ввод | 7/7 | [XML](tests/Record.xml.gz) |
| Continue после перезапуска Unity | 1/1 | [XML](tests/Cold.xml.gz) · [Слот](tests/wave-checkpoint-v1.json) |
| Полный EditMode | 1615/1615 | [XML](tests/EditMode.xml.gz) |
| Полный графический PlayMode | 297/297 | [XML](tests/PlayMode.xml.gz) |
| Статика | 38/38, версия, packages, meta, GUID, asmdef | [Лог](tests/static.txt) |
| Тесты Python-экспортёров | iOS 22/22, Android 12/12 | Тестовые окружения |
| Верификатор XML и git diff --check | PASS | Все шесть отчётов без пропусков, ошибок и неопределённых результатов |

Проверены обе стороны каждого рецепта на L1/L2/L3, полный зачёт затрат, возврат 346 из 495 на L3, повтор команды, смена уровня, удаление партнёра, отсутствие денег, запрет в бою и на паузе. Пример холодного старта — Tide → Storm при наличии Gale, продажа Gale, остаток 240 − 60 − 80 − 50 + 56 = 106. Новый процесс открывает главное меню и нажимает Continue. Восстановлены Storm №1 на (-2,0), 106 золота и неизменённые байты файла. Сравнить SHA-256 [до](tests/cold-before.sha256) и [после](tests/cold-after.sha256).

Проверены обе версии для всех десяти карт, восстановление исторического запасного файла после повреждения нового, сохранение Steam без партнёра и рекорды по версиям. 3★ v4 и 2★ v5 дают 3★ за остров. Ещё 3★ на Мосту дают сумму 6 и открытую награду после повторного чтения. В 210 из 297 PlayMode проверок классы с историческими сценариями явно выбирают прежние правила в Editor. Новый маршрут через меню, Retry и Next Mission проверяется отдельно в [HybridPanelTests](../../../Assets/_Game/Tests/PlayMode/HybridPanelTests.cs).

## Независимое ревью

На `bd53ef13` независимый ревьюер проверил изменения относительно #193, XML, исходные данные, кадры и ролик. Пересчёт подтвердил таблицы баланса. На `cf252919` повторно проверены код, целевые отчёты и обновлённые кадры. Все четыре замечания сняты. Ревьюер не выполнял собственный запуск Unity. Это проверка реализации в текущей задаче, решение о слиянии остаётся у владельца.

### Исправления

- **P1, два касания.** В первом воспроизведении удержание «Улучшить» с одновременным выбором Steam списывало 40 золота при отпускании. В тесте `TwoTouchesCannotChangePendingPurchase` ожидалось 110, получено 70. Теперь `EvolutionButton` запоминает указатель. Выбор другой строки или закрытие панели отменяет удержанное подтверждение. Синтетический Touchscreen через Input System оставляет 110 при отпускании и 70 только после следующего полного нажатия. В `Record` также проверен Continue v4 с выбором Flame через меню текущего выпуска.
- **P2, обучение.** У нового старта отметка первой клетки перенесена на (-2,0), рядом с изгибом дороги. При достаточном золоте лис предлагает поставить ещё одну башню. После раннего Steam [перед волной 2](tutorial-2.png) он объясняет пересечение радиусов двух основ. Встроенный эффект не завершает урок. После настоящей реакции Tide и Gale [перед волной 3](tutorial-3.png) появляется подсказка о преобразовании.
- **P3, фон.** При открытии панели камера подгоняет только фоновые плоскости под высоту кадра. Проверены верх и низ всех трёх слоёв в Святилище и возврат масштаба после закрытия. Обновлены кадры обоих форматов и контроль Моста.
- **P3, диагностика сборок.** Текст ошибки проверки контента теперь указывает v5 в обоих экспортёрах Unity.

## Кадры Unity Play Mode

Снимки в исходном разрешении. Для сравнения выбрана одна и та же Flame I на (-2,0). В 16∶10 и 20∶9 видны выбранная башня, ворота и дорога до Сердца. При открытии панель занимает правую часть экрана, камера показывает поле слева. В тесте дополнительно проверены точки маршрута и возврат исходного viewport.

| Состояние | 1600×1000 RU | 1600×1000 EN | 1600×720 RU | 1600×720 EN |
|---|---|---|---|---|
| До HYBRID.1 | [v4](16x10/before.png) | — | [v4](20x9/before.png) | — |
| Каталог | [RU](16x10/Russian/01-catalog.png) | [EN](16x10/English/01-catalog.png) | [RU](20x9/Russian/01-catalog.png) | [EN](20x9/English/01-catalog.png) |
| Улучшение | [RU](16x10/Russian/02-upgrade.png) | [EN](16x10/English/02-upgrade.png) | [RU](20x9/Russian/02-upgrade.png) | [EN](20x9/English/02-upgrade.png) |
| Нет партнёра | [RU](16x10/Russian/03-locked.png) | [EN](16x10/English/03-locked.png) | [RU](20x9/Russian/03-locked.png) | [EN](20x9/English/03-locked.png) |
| Покупка Tide | [RU](16x10/Russian/04-partner.png) | [EN](16x10/English/04-partner.png) | [RU](20x9/Russian/04-partner.png) | [EN](20x9/English/04-partner.png) |
| Выбор рецепта | [RU](16x10/Russian/05-available.png) | [EN](16x10/English/05-available.png) | [RU](20x9/Russian/05-available.png) | [EN](20x9/English/05-available.png) |
| Предпросмотр Steam | [RU](16x10/Russian/06-preview.png) | [EN](16x10/English/06-preview.png) | [RU](20x9/Russian/06-preview.png) | [EN](20x9/English/06-preview.png) |
| Steam | [RU](16x10/Russian/07-steam.png) | [EN](16x10/English/07-steam.png) | [RU](20x9/Russian/07-steam.png) | [EN](20x9/English/07-steam.png) |
| Не хватает золота | [RU](16x10/Russian/08-gold.png) | [EN](16x10/English/08-gold.png) | [RU](20x9/Russian/08-gold.png) | [EN](20x9/English/08-gold.png) |
| Continue | [RU](16x10/Russian/09-continue.png) | [EN](16x10/English/09-continue.png) | [RU](20x9/Russian/09-continue.png) | [EN](20x9/English/09-continue.png) |
| Предпросмотр Storm | [RU](16x10/Russian/10-storm-preview.png) | [EN](16x10/English/10-storm-preview.png) | [RU](20x9/Russian/10-storm-preview.png) | [EN](20x9/English/10-storm-preview.png) |
| Storm | [RU](16x10/Russian/11-storm.png) | [EN](16x10/English/11-storm.png) | [RU](20x9/Russian/11-storm.png) | [EN](20x9/English/11-storm.png) |
| Мост после Next Mission | — | [Мост](16x10/bridge.png) | — | [Мост](20x9/bridge.png) |

[Победы четырьмя стратегиями](BALANCE.md#как-повторить-четыре-победы) также сняты в [20∶9](20x9). В тесте используется ускоренное продвижение настоящей симуляции до конца волны. Выбор клетки выполняется через контроллер, действия панели через обработчики кнопок. Видео содержит 129 последовательных снимков Game View в контрольных состояниях, 15 кадров/с, 8,6 с, H.264, без звука и курсора. Паузы для чтения заданы тестом.

## Арт и воспроизведение

Владелец предоставил концепт «Подготовка, выбор огненного змея». Использованы его композиция, палитра и иерархия. В рабочей версии показаны только реальные рецепты. Рамки рисует `EvolutionFrame` через uGUI. Иллюстрации результата собирает `TowerEvolutionPanel` из существующих слоёв префабов соответствующего уровня, включая [Steam](../../ART_REWORK_1D_STEAM.md) и [Storm](../../ART_REWORK_1E_STORM.md). Значки, шрифты и ветка сакуры уже есть в проекте. Сцены, модели, импорт текстур, шейдеры, URP и пакеты не менялись. Пересборка панели происходит при первом выборе башни. Ссылки на визуалы проверены в Battle на Святилище и контрольной карте Моста.

macOS 27.0.1 arm64, Unity 6000.3.28f1. Последовательные запуски в существующем checkout. В [скрипте](tests/run) закреплены iOS build target и отключённая компиляция Burst. Полный EditMode в batchmode с nographics, полный PlayMode в графическом Editor. Первые два точечных запуска до реализации выполнялись в batchmode с параметрами ниже. Исходная версия теста Historical писала кадры в каталог screens. Для повтора с текущим кодом используется отдельный путь.

```bash
D=TestResults/HYBRID.1
mkdir -p "$D"
cp Docs/review/HYBRID.1/tests/run "$D/unity"
U=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
"$U" -batchmode -projectPath "$PWD" -runTests -testResults "$PWD/$D/V4.xml" -logFile "$PWD/$D/V4.log" -testPlatform EditMode -testFilter HybridBalanceTests.Baseline
VEILWARD_HYBRID="$PWD/$D/screens" "$U" -batchmode -projectPath "$PWD" -runTests -testResults "$PWD/$D/Before.xml" -logFile "$PWD/$D/Before.log" -testPlatform PlayMode -testFilter HybridPanelTests.Historical
VEILWARD_HYBRID_COLD=write VEILWARD_HYBRID="$PWD/$D/record" bash "$D/unity" Record play -testFilter HybridPanelTests
shasum -a 256 "$D/cold/wave-checkpoint-v1.json" > "$D/cold-before.sha256"
VEILWARD_HYBRID_COLD=read bash "$D/unity" Cold play -testFilter HybridPanelTests.ResumeEvolutionFromDisk
shasum -a 256 "$D/cold/wave-checkpoint-v1.json" > "$D/cold-after.sha256"
cmp "$D/cold-before.sha256" "$D/cold-after.sha256"
bash "$D/unity" EditMode edit
bash "$D/unity" PlayMode play
for x in V4 Before Record Cold EditMode PlayMode; do
  python3 Scripts/verify_unity_test_results.py "$D/$x.xml" || exit 1
done
cmp "$D/baseline.csv" Docs/review/HYBRID.1/baseline.csv
ffmpeg -v error -framerate 15 -i "$D/record/frames/%04d.jpg" -c:v libx264 -preset medium -crf 17 -pix_fmt yuv420p -movflags +faststart -y "$D/evolution.mp4"
./Scripts/run-static-checks.sh
python3 Scripts/tests/test_ios_export.py
python3 Scripts/tests/test_android_export.py
git diff --check origin/main
```

В ходе разработки первые полные прогоны показали 18 ошибок EditMode и 168 PlayMode на старых ожиданиях и сценариях с прежним запуском. Разделены версии, исправлены проверки актуальных ID и кадрирование. Для итогового PlayMode использован графический Editor. Автоматическую пересериализацию Unity в материалах, профиле рендера и файлах генератора сцен исключили из изменений. В исходных тестах есть предупреждение CS0219 в BossGreedySearchTests. Итоговые отчёты выше проверены заново.

## NOT VERIFIED / BLOCKED

Физические iOS и Android, касания на устройстве, APK, пользовательские метрики, полная калибровка миссий 2–10 и финальная художественная приёмка не входят в этот прогон. Закрытое тестирование, G2, merge и релиз требуют отдельных решений. Результаты CI и независимого ревью фиксируются в PR.
