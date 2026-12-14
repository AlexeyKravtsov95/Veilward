# Воспроизведение MAP.REWORK.1

Запуски шли последовательно в существующем checkout. macOS, Metal, Apple M4 Pro, Unity 6000.3.28f1. Цель iOS, без экспорта игрока. [Обёртка](tests/run) фиксирует все параметры Unity. Для штатной сборки нужен закрытый редактор. Команды запускаются из корня проекта. Эталонные файлы в Docs уже включены в PR.

## Проверка приложенных материалов без Unity

```bash
set -e
R=Docs/review/MAP.REWORK.1
D="$PWD/TestResults/MAP1"
mkdir -p "$D"
for suite in Base After Art403 EditMode PlayMode; do
  gzip -dc "$R/tests/$suite.xml.gz" > "$D/check-$suite.xml"
  python3 -B Scripts/verify_unity_test_results.py "$D/check-$suite.xml"
done
diff -u "$R/tests/round-1.sha256" "$R/tests/round-2.sha256"
shasum -c "$R/tests/round-2.sha256" -a 256
python3 -B "$R/tests/compare.py" "$R" "$R/waves.csv"
```

Первая команда compare.py с сохранённой выборкой перепроверяет переданные строки относительно HYBRID.3. Для независимого прогона нужен полный EditMode и вызов без аргументов. Скрипт пересоздаёт metrics.csv и waves.csv. В копиях XML для PR домашний каталог заменён на ~.

## Повтор в Unity

```bash
R=Docs/review/MAP.REWORK.1
D="$PWD/TestResults/MAP1"
mkdir -p "$D"
cp "$R/tests/run" "$D/"
chmod +x "$D/run"
FILTER='HybridPanelTests.DayIslands;BridgeFlyerComparisonTests.FlyerComparison_RecordsMatchedWaveAndLeavesCampaignUntouched'
```

Следующий блок относится только к исходному состоянию с тестовой оснасткой `c009ffe8`. На новой версии он снял бы уже изменённую карту. Для обычной проверки сравнивайте с сохранённой папкой before.

```bash
VEILWARD_ISLANDS="$D/before" VEILWARD_BRIDGE_FLYER_CAPTURE_DIR="$D/flyer-before" \
  "$D/run" Base play -testFilter "$FILTER"
python3 -B Scripts/verify_unity_test_results.py "$D/Base.xml"
```

На версии из PR [скрипт пересборки](tests/rebuild.sh) вызывает по порядку RebuildSanctuaryLandscape, RebuildBridgeMission и RebuildWindGardenMission. После двух проходов сравниваются SHA-256 и выполняется IosBuild.ValidateProject с проверкой порядка сцен, сохранённых Battle, MainMenu и ссылок. Графический PlayMode запускается без batchmode и nographics. Форматы Game View переключает CampaignMenuTestUi.AtGameViewSizes.

```bash
bash "$R/tests/rebuild.sh"
"$D/run" Art403 edit -testFilter 'BattleEnvironmentTests.Art403_EnvironmentBudgetsSharedMaterialsPeripheralClearanceAndRouteContinuity'
VEILWARD_ISLANDS="$D/preview" VEILWARD_ISLAND_CLIP="$D/clips" \
  VEILWARD_BRIDGE_FLYER_CAPTURE_DIR="$D/flyer-after" "$D/run" After play -testFilter "$FILTER"
python3 -B Scripts/verify_unity_test_results.py "$D/After.xml"
mkdir -p "$D/review"
cp -R "$R/before" "$D/review/"
cp -R "$D/preview" "$D/review/after"
cp "$D/flyer-after/flyer-v1-mixed-bridge.png" "$D/review/after/flyer.png"
cp "$R"/sketch*.jpg "$D/review/"
bash "$R/tests/clips.sh" "$D" "$D/review"
bash "$R/tests/views.sh" "$D/review"
"$D/run" PlayMode play
python3 -B Scripts/verify_unity_test_results.py "$D/PlayMode.xml"
"$D/run" EditMode edit
python3 -B Scripts/verify_unity_test_results.py "$D/EditMode.xml"
cmp Docs/review/HYBRID.3/data/attribution.csv TestResults/HYBRID.3/replay/attribution.csv
python3 -B "$R/tests/compare.py" "$D/review"
./Scripts/run-static-checks.sh
git diff --check
git diff --check 545d0f7f
```

Для отдельной сверки 3 и 5 использован FFmpeg с двумя входами start.jpg и фильтром `-filter_complex ssim -f null -`. Для новой съёмки используйте пустые каталоги вывода. Перезапись текущих тестовых отчётов в TestResults выполняется штатными тестами проекта. Полные наборы также перезаписывают сцены и вспомогательные материалы в ходе тестов сборки. Перед запуском проверен git status, до и после каждого набора сверены изменённые пути и восстановлены только созданные редактором различия. В частности, автопереход Mobile_RPAsset с 12 на 13 в PR не вошёл. Подмены рабочих файлов проекта или изменения игровых настроек ради результатов не требуются.

## Диагностика

На подготовительном прогоне ввода потребовалось дождаться обработки касания и обновления объектов после строительства. До финального варианта исправлены глубина дальнего слоя Святилища, вписывание правого берега на 4×3 и сброс очереди URP после открытия. Первое полное выполнение EditMode дало 1672/1673. Art403 обращался к удалённой группе Peripheral Sanctuary Garden. Теперь тест контролирует глубину каждой вершины всех декоративных слоёв кроме собственно дороги, ворот и финиша. Проверки материалов, бюджета и непрерывности пути сохранены. Повторный запуск Art403 прошёл 1/1.

## VERIFIED

| Проверка | Доказательство | Результат |
|---|---|---|
| Графический PlayMode на базе | [Base](tests/Base.xml.gz) | 2/2 |
| Графический PlayMode после | [After](tests/After.xml.gz) | 2/2 |
| Отдельная проверка изменённого контракта | [Art403](tests/Art403.xml.gz) | 1/1 |
| Полный EditMode | [XML](tests/EditMode.xml.gz) | 1673/1673 |
| Полный PlayMode | [XML](tests/PlayMode.xml.gz) | 318/318 |
| XML verifier | Все пять архивов распакованы и проверены | 5/5, skipped и inconclusive 0 |
| run-static-checks.sh | [Вывод](tests/static.txt) | 38/38, версия, packages, .meta, GUID и asmdef прошли |
| Пересборка, повторное открытие и ValidateProject | [Первый](tests/round-1.sha256) и [второй](tests/round-2.sha256) проходы | 48/48, выход валидатора 0 |

Игровой код, ассеты и тесты соответствуют `9f13f871df8bcc781eeb4a9fbf3d106b361c0771`. Коммит с материалами ревью затрагивает только Docs и ArtSource. Статус удалённой Quality Gates и независимое ревью доступны в PR.
