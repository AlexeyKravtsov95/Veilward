# HYBRID.2 · Материалы для ревью

14.12.2026 · база 19fb39ebdedfb2507111579191b12f01aadfee30 (#194) · код 261635c0fe036067920efa820c504d1b0e09ae6f

[ТЗ и приёмка](../../HYBRID_2.md) · [Измерения и выводы](BALANCE.md) · [Источники и права](../../../ArtSource/InkAndLanterns/Hybrid2.md) · [XML и слоты](tests/)

[Выбор и эволюция двух башен](evolution.mp4) · [Четыре гибрида, плотная волна и Страж на ×1 и ×2](combat.mp4)

## VERIFIED

| Проверка | Результат |
|---|---|
| Статика | 38/38, версия, packages, asmdef, GUID и .meta. [Журнал](tests/static.txt) |
| Полный EditMode | 1644/1644, [XML](tests/EditMode.xml.gz) |
| Полный графический PlayMode | 307/307, [XML](tests/PlayMode.xml.gz) |
| Импорт Ink | [12/12 PNG побайтно и 12/12 SHA-256](tests/ink.txt), проверки префабов и ссылок в InkBattleArtTests и валидаторах сцен |
| Тесты скриптов экспорта | [iOS 22/22](tests/ios.txt), [Android 12/12](tests/android.txt), тестовые окружения |
| Холодный Continue | Два процесса, [запись](tests/ColdWrite.xml.gz) и [чтение](tests/ColdRead.xml.gz) по 1/1 для обеих семей. [Хеши до](tests/cold-write.sha256) и [после](tests/cold-read.sha256) совпали |
| Контроль #194 | Контроль переносов 1/1, кадры 1/1. Позиция 0, четыре плана без Печати — 20/20. В 36 переносах побайтное совпадение обоих CSV |
| Кампания | Старые планы 280 побед из 280. С новыми гибридами 154 из 160. Все 10 карт завершены с обоими наборами. [Разбор Last Seal](BALANCE.md#десять-миссий) |

Полные прогоны без фильтра, skipped и inconclusive равны нулю. XML каждого указанного запуска проверен штатным verifier. В опубликованных XML префикс домашнего каталога заменён на ~, затем проверка выполнена ещё раз. CI и статус независимого ревью фиксируются на странице PR для его последнего SHA.

**История проверок.** В первом полном EditMode 1636/1638, два падения FinalWave_ReplaysWithAndWithoutSeal. При загрузке Моста v1 универсальная проверка совместимости перехватывала вызов исторической фабрики. В 8b095c7f маршрут исправлен и добавлена отдельная проверка исходных волн. После исправления Моста полные серии дали 1643/1643 и 305/305. При проверке записи найдена рассинхронизация числа брони с расколом. Финальный набор проверяет также смену брони 5 → 2 → 5 без изменения ОЗ.

**Исторические сессии.** Тесты v4 с выбором и v5 с двумя рецептами открывают файлы через меню v6. Проверены загрузка исходных волн Моста, матрица из трёх выпусков десяти миссий, отказ v5 от новых типов, отдельные рекорды, максимум по карте и сохранение награды. У v6 проверены четыре рецепта в обе стороны на трёх уровнях, обновление эффектов, продажа, устаревшие предложения, повторное нажатие, Retry и Next Mission. Основной файл и резервная копия проверяются через WaveCheckpointStore, включая повреждение основного файла в тестовом каталоге.

**Холодный старт.** После удаления партнёра на поле одна башня с ID 1 и вложениями 110. Wildfire оставляет 240 − 110 − 80 + 56 = 106, Magma оставляет 240 − 110 − 90 + 63 = 103. [Огненный змей](after/wildfire-continue.png) · [Лавовый страж](after/magma-continue.png) · [файлы тестового слота](tests/cold/). Игра не списывает золото при восстановлении.

## Исправления по независимому ревью PR #195

На e1fa9b3a независимый ревьюер проверил изменения, XML 1643/1643 и 306/306, хеши, CSV, панели, сцены и кадры обеих видеозаписей. Результат первого прохода — требуются исправления.

- **P1.** В главном меню v2 семи карт от Wind Garden до Last Seal не совпадал ни с первой, ни с последней версией. До исправления AllPreviousMissionsFromMenu воспроизвёл отказ на wind-garden-v2. В 4a523648 выбор карты идёт через известный индекс миссии с сохранением тестового режима Обсерватории. Проверка допустимости версии остаётся в TryNormalize. [Проверка меню 3/3](tests/MenuAfter.xml.gz) включает десять независимых слотов #194 с проверкой маршрута, исходных правил, координат, золота, рецептов и неизменности файла.
- **P2.** В 261635c0 огненные ветви и отложенные дуги следуют за центрами целей по ID из событий. При исчезновении контакт остаётся в последней точке. [Целевые тесты 33/33](tests/Contact.xml.gz) и [Play Mode 3/3](tests/ContactPlay.xml.gz) проверяют движущиеся цели, потерю контакта, повторное использование слота и соответствие фактического конца ветви живому врагу в сцене с допуском 0,001 единицы на [×1](after/16x10/1x-contact.png) и [×2](after/16x10/2x-contact.png). Обновлены бой, контрольные снимки и замеры.
- **P3.** В [GDD](../../GDD.md) дополнена таблица доплат для всех восьми направлений.

## Кадры штатной Battle

| Формат и язык | Огненный змей | Лавовый страж |
|---|---|---|
| 1600×720 RU | [Рецепт](after/20x9/Russian/wildfire-preview.png) | [Рецепт](after/20x9/Russian/magma-preview.png) |
| 1600×720 EN | [Рецепт](after/20x9/English/wildfire-preview.png) | [Рецепт](after/20x9/English/magma-preview.png) |
| 1600×1000 RU | [Рецепт](after/16x10/Russian/wildfire-preview.png) | [Рецепт](after/16x10/Russian/magma-preview.png) |
| 1600×1000 EN | [Рецепт](after/16x10/English/wildfire-preview.png) | [Рецепт](after/16x10/English/magma-preview.png) |
| Нет основы | [Ветер](after/20x9/Russian/wildfire-locked.png) | [Камень](after/20x9/Russian/magma-locked.png) |
| Не хватает золота | [При наличии обеих основ](after/16x10/Russian/wildfire-gold.png) | [При наличии обеих основ](after/16x10/Russian/magma-gold.png) |
| Подтверждение | [Результат](after/20x9/Russian/wildfire-evolved.png) | [Результат](after/20x9/Russian/magma-evolved.png) |

[Пара L1](after/20x9/level-1.png) · [L2](after/20x9/level-2.png) · [L3](after/20x9/level-3.png) · [эволюция на L3](after/20x9/max.png) · [контроль Моста](after/20x9/bridge.png) · [Летуны](after/16x10/flyers.png) · [ответвления](after/16x10/1x-spread.png) · [Страж ×2](after/16x10/2x-warden.png)

В кадрах показаны характерные для референса изогнутый огненный силуэт с бирюзовым следом и фонарь. У Magma ступенчатый алтарь, крупные каменные плечи и раскалённые швы. Четвёртая строка размещена за счёт шага строк. Сохранены характеристики и продажа. Вместо иллюстративной цены 90 указана реальная доплата, для Flame L1 она равна 40. Фон карты штатный.

| Объект | До | После |
|---|---|---|
| Flame | [Панель](before/20x9/flame.png) | [Панель](after/20x9/flame.png) |
| Tide | [Панель](before/20x9/tide.png) | [Панель](after/20x9/tide.png) |
| Steam | [Полёт](before/20x9/steam-flight.png) · [попадание](before/20x9/steam-impact.png) | [Полёт](after/20x9/steam-flight.png) · [попадание](after/20x9/steam-impact.png) |
| Storm | [Полёт](before/20x9/storm-flight.png) · [попадание](before/20x9/storm-impact.png) | [Полёт](after/20x9/storm-flight.png) · [попадание](after/20x9/storm-impact.png) |
| HUD Стража при расколе, кадр 250 внутри HYBRID.2 | [До исправления](before/16x10/warden-armor.jpg) | [После](after/16x10/warden-armor.jpg) |

До реализации сняты кадры и получены CSV на игровом коде #194. Для съёмки использовался тот же MatchedAttacks с Load(Current) и перенаправлением вывода. На v6 используется Load(Latest). Кадры и видео получены из Unity Play Mode через ScreenCapture. При проверке рецептов заданы отступы 44 px по горизонтали и 20 px по вертикали. Дополнительный сценарий нехватки золота снят после новой загрузки с обычной областью экрана. В ролике выбора вызываются обработчики кнопок. Два одновременных касания, пауза, Back и возврат камеры проверялись отдельно через SyntheticTouchscreen. Для показа L1–L3 на одном поле выдано 3000 тестового золота, на Мосту и Террасах 500. В боевом ролике восьмая волна запущена с 800 для одновременного показа четырёх гибридов. Время подаётся через AdvanceFrame с шагом 1/15 с. Ни один такой слот не используется в балансовых контрольных прогонах.

## Стоимость обновления

macOS 27.0.1 (26A434), Apple M4 Pro, Metal, Unity 6000.3.28f1, iOS target, Mobile URP, Burst отключён при прогоне. Одинаковая волна Святилища, башни и координаты. В каждом случае 240 вызовов AdvanceFrame(1/30) без захвата внутри замера. В [исходных](before/20x9/cpu.csv) и [новых](after/20x9/cpu.csv) CSV идут имя, первый и последний тик, суммарные микросекунды Stopwatch и разность GC.GetAllocatedBytesForCurrentThread. Второй формат [до](before/16x10/cpu.csv) и [после](after/16x10/cpu.csv).

| Семейство и тики | 1600×720, мкс | 1600×1000, мкс | Managed bytes до и после |
|---|---:|---:|---:|
| Steam 35–275 | 8081 → 6893 | 5857 → 6167 | 0 → 0 |
| Storm 11–251 | 6299 → 6288 | 5428 → 6005 | 0 → 0 |

По одному замеру на комбинацию. Самый большой рост +10,63% на Storm в 16×10, или +577 мкс за 240 шагов и около 2,4 мкс на шаг. До правки P2 максимальный рост был +4,35%. Выборка не позволяет отделить шум от изменения производительности. Время отрисовки, нагрузка GPU, пиковая нагрузка всей волны и аллокации других потоков этим способом не измерены.

## Воспроизведение

Выполнять из корня проекта в одном checkout при закрытом Editor. Раннер вызывает Unity с абсолютными путями, графическим PlayMode и тестовой платформой iOS. Для каждой повторной съёмки использовать пустую папку вывода, так как cpu.csv дописывается. Шаг импорта требуется при пересборке из мастер-листов. В ранее сохранённых сценах Unity может менять порядок YAML. Проверять diff отдельно. В PR оставлены только ссылки на новые префабы.

```bash
D="$PWD/TestResults/HYBRID.2"
mkdir -p "$D/after"
cp Docs/review/HYBRID.2/tests/run "$D/run"
chmod +x "$D/run"
./Scripts/run-static-checks.sh
python3 -B Scripts/tests/test_ios_export.py
python3 -B Scripts/tests/test_android_export.py
python3 -B ArtSource/InkAndLanterns/prepare_sprites.py --family hybrids --check
python3 -B ArtSource/InkAndLanterns/prepare_sprites.py --family hybrids --check-hashes
"$D/run" Art build Veilward.Editor.InkBattleArtBuilder.ImportAndBindExpandedHybrids
"$D/run" Extras edit -testFilter 'HybridEvolutionTests;BossPresentationTests'
VEILWARD_HYBRID="$D/after" "$D/run" Panels play -testFilter 'HybridPanelTests.FourthRowTouchAndBack;HybridPanelTests.ExpandedPanel;HybridPanelTests.MatchedAttacks'
VEILWARD_HYBRID2_COLD=write "$D/run" ColdWrite play -testFilter HybridPanelTests.ExpandedColdContinue
(cd "$D/cold" && shasum -a 256 */wave-checkpoint-v1.json) > "$D/cold-write.sha256"
VEILWARD_HYBRID2_COLD=read VEILWARD_HYBRID="$D/after" "$D/run" ColdRead play -testFilter HybridPanelTests.ExpandedColdContinue
(cd "$D/cold" && shasum -a 256 */wave-checkpoint-v1.json) > "$D/cold-read.sha256"
cmp "$D/cold-write.sha256" "$D/cold-read.sha256"
VEILWARD_HYBRID="$D/after" "$D/run" Gallery play -testFilter 'HybridPanelTests.ExpandedGallery;HybridPanelTests.FourAttacksAtBothSpeeds'
VEILWARD_HYBRID="$D/after" "$D/run" Effects play -testFilter 'HybridPanelTests.ExpandedPanel;HybridPanelTests.MistFlyerAtImpact;HybridPanelTests.FourAttacksAtBothSpeeds;HybridPanelTests.PreviousRecipesFromCurrentMenu'
ffmpeg -v error -framerate 15 -i "$D/after/frames/%04d.jpg" -an -c:v libx264 -crf 17 -pix_fmt yuv420p -movflags +faststart "$D/evolution.mp4"
ffmpeg -v error -framerate 15 -i "$D/after/16x10/combat/%04d.jpg" -an -c:v libx264 -crf 17 -pix_fmt yuv420p -movflags +faststart "$D/combat.mp4"
"$D/run" MenuAfter play -testFilter 'HybridPanelTests.AllPreviousMissionsFromMenu;HybridPanelTests.PreviousRecipesFromCurrentMenu;HybridPanelTests.ContinueV4FromCurrentMenu'
"$D/run" Contact edit -testFilter 'HybridProjectileTests;ExpandedHybridTests;BattleReactionPlayModeTests'
mkdir -p "$D/retest"
VEILWARD_HYBRID="$D/retest" "$D/run" ContactPlay play -testFilter 'HybridPanelTests.FourAttacksAtBothSpeeds;HybridPanelTests.MistFlyerAtImpact;HybridPanelTests.MatchedAttacks'
ffmpeg -v error -framerate 15 -i "$D/retest/16x10/combat/%04d.jpg" -an -c:v libx264 -threads 2 -crf 17 -pix_fmt yuv420p -movflags +faststart "$D/retest/combat.mp4"
"$D/run" EditMode edit
"$D/run" PlayMode play
for name in Extras Panels ColdWrite ColdRead Gallery Effects MenuAfter Contact ContactPlay EditMode PlayMode; do
  python3 Scripts/verify_unity_test_results.py "$D/$name.xml"
done
cmp Docs/review/HYBRID.2/before/isolated.csv "$D/measure/isolated.csv"
cmp Docs/review/HYBRID.2/before/isolated-waves.csv "$D/measure/isolated-waves.csv"
python3 -B Docs/review/HYBRID.2/tests/check_balance.py
git diff --check origin/main...HEAD
```

Контроль перед реализацией запускался тем же раннером с выводом в before. Команды для старого кода сохранены для аудита.

```bash
"$D/run" Control edit -testFilter HybridBalanceTests.IsolatedNeighborMoves
VEILWARD_HYBRID="$D/before" "$D/run" Before play -testFilter HybridPanelTests.MatchedAttacks
```

## NOT VERIFIED / BLOCKED

- Физические iOS и Android, реальные вырезы дисплея, нагрев, GPU, экспорт и установка приложения не проверялись. APK/AAB, публикация и слияние в объём этапа не входят.
- В плотной группе у поворота крупные силуэты временно перекрывают часть дороги и соседей. На 16×10 требуется проверить читаемость HUD и маркеров на реальном экране. Контроль для [HYBRID.3](../../ROADMAP.md). Художественная приёмка и подтверждение прав на выпуск мастер-листов остаются за владельцем.
- Ограниченные экспериментальные планы не доказывают баланс всех стратегий кампании. Выбор благословений и переработка обучения отнесены к HYBRID.3.
