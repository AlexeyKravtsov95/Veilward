# HYBRID.1 · Исправления P2.1 и P2.2 в PR #194

Исходный коммит `07ddbced`. Код проверки и панели — `2cb1f11e`. [Таблица 36 переносов](../BALANCE.md#p21--перенос-одной-башни) · [Результаты CSV](isolated.csv) · [Журнал по волнам](isolated-waves.csv) · [Видео Steam](evolution.mp4)

## VERIFIED

| Проверка | Результат | Отчёт |
|---|---|---|
| Изолированные переносы без Печати | 1/1, 43 симуляции | [Paired.xml](tests/Paired.xml.gz) |
| Реальная сцена Battle и панель в Play Mode | 8/8 | [Record.xml](tests/Record.xml.gz) |
| Полный EditMode | 1616/1616 | [EditMode.xml](tests/EditMode.xml.gz) |
| Полный графический PlayMode | 298/298, включая 210 в классах с историческими сценариями | [PlayMode.xml](tests/PlayMode.xml.gz) |
| Continue после перезапуска на слоте с 07ddbced | 1/1, SHA-256 совпала с [исходной](../tests/cold-before.sha256) | [Cold.xml](tests/Cold.xml.gz) |
| XML verifier и git diff --check | PASS, пять отчётов без пропусков и неопределённых результатов | [Отчёты](tests) |
| Модульные проверки скриптов экспорта | iOS 22/22, Android 12/12 | Тестовые окружения |
| Статические проверки | 38/38 и проверка проекта | [Лог](tests/static.txt) |

**P2.1.** В [HybridBalanceTests](../../../../Assets/_Game/Tests/EditMode/HybridBalanceTests.cs) четыре исходные расстановки, 36 одиночных переносов, три дополнительных контроля. Проверены равенство очередей, типов, уровней и вложений, точное число изменённых координат, соседство по стороне и доступность клетки. В трёх случаях задержка покупки из-за утечек воспроизведена также в контрольной расстановке. Номер соответствующего контроля записан в `controlPosition`. Все исходные волны совпадают с позицией 0 предыдущего прогона. Повторный запуск в полном EditMode дал побайтно те же CSV. Ветка не меняет параметры v5.

**P2.2.** [Сценарий RecipeFormulaBothDirections](../../../../Assets/_Game/Tests/PlayMode/HybridPanelTests.cs) проверяет выбор каждой основы в обоих рецептах. Для каждого направления проверяются отсутствие партнёра, доступная покупка и нехватка денег при наличии обоих партнёров. Всего 48 сочетаний состояния, направления, языка и формата в прогоне `Record`. При переходе на обычное улучшение значки исчезают. Просмотр вариантов сохраняет бюджет.

### Сравнение в игровом масштабе

| Контроль | До | После |
|---|---|---|
| Steam из Tide, 16∶10 RU | [Кадр](../16x10/Russian/05-available.png) | [Кадр](16x10/Russian/05-available.png) |
| Storm из Gale, 20∶9 EN | [Кадр](../20x9/English/10-storm-preview.png) | [Кадр](20x9/English/10-storm-preview.png) |
| Обычное улучшение на Мосту, 16∶10 | [Кадр](../16x10/bridge.png) | [Кадр](16x10/bridge.png) |
| Обычное улучшение на Мосту, 20∶9 | [Кадр](../20x9/bridge.png) | [Кадр](20x9/bridge.png) |

### Матрица предпросмотра

| Выбранная башня и результат | Состояние | 1600×720 RU | 1600×720 EN | 1600×1000 RU | 1600×1000 EN |
|---|---|---|---|---|---|
| Flame → Steam | Нужна Tide | [RU](20x9/Russian/steam-flame-locked.png) | [EN](20x9/English/steam-flame-locked.png) | [RU](16x10/Russian/steam-flame-locked.png) | [EN](16x10/English/steam-flame-locked.png) |
| Flame → Steam | Доступно | [RU](20x9/Russian/steam-flame-available.png) | [EN](20x9/English/steam-flame-available.png) | [RU](16x10/Russian/steam-flame-available.png) | [EN](16x10/English/steam-flame-available.png) |
| Tide → Steam | Нужна Flame | [RU](20x9/Russian/steam-tide-locked.png) | [EN](20x9/English/steam-tide-locked.png) | [RU](16x10/Russian/steam-tide-locked.png) | [EN](16x10/English/steam-tide-locked.png) |
| Tide → Steam | Доступно | [RU](20x9/Russian/steam-tide-available.png) | [EN](20x9/English/steam-tide-available.png) | [RU](16x10/Russian/steam-tide-available.png) | [EN](16x10/English/steam-tide-available.png) |
| Tide → Storm | Нужна Gale | [RU](20x9/Russian/storm-tide-locked.png) | [EN](20x9/English/storm-tide-locked.png) | [RU](16x10/Russian/storm-tide-locked.png) | [EN](16x10/English/storm-tide-locked.png) |
| Tide → Storm | Доступно | [RU](20x9/Russian/storm-tide-available.png) | [EN](20x9/English/storm-tide-available.png) | [RU](16x10/Russian/storm-tide-available.png) | [EN](16x10/English/storm-tide-available.png) |
| Tide → Storm | Не хватает золота | [RU](20x9/Russian/storm-tide-gold.png) | [EN](20x9/English/storm-tide-gold.png) | [RU](16x10/Russian/storm-tide-gold.png) | [EN](16x10/English/storm-tide-gold.png) |
| Gale → Storm | Нужна Tide | [RU](20x9/Russian/storm-gale-locked.png) | [EN](20x9/English/storm-gale-locked.png) | [RU](16x10/Russian/storm-gale-locked.png) | [EN](16x10/English/storm-gale-locked.png) |
| Gale → Storm | Доступно | [RU](20x9/Russian/storm-gale-available.png) | [EN](20x9/English/storm-gale-available.png) | [RU](16x10/Russian/storm-gale-available.png) | [EN](16x10/English/storm-gale-available.png) |

Формула находится над описанием, рядом с иллюстрацией. На трёхстрочной панели Tide место под иллюстрацию по высоте выросло с 71 до 86 единиц uGUI, ширина осталась 124. Размеры шрифтов описания и характеристик сохранены. На кадрах видны текст требования, выбранная башня, радиус, дорога и ворота. Видео показывает каталог, закрытый рецепт, постройку партнёра, выбор обеих сторон Steam и подтверждение. Это 129 кадров игрового окна Editor с автоматизированным вводом, H.264, 1600×1000, 15 кадров/с, 8,6 с, без звука.

[Панель](../../../../Assets/_Game/Scripts/Presentation/TowerEvolutionPanel.cs) использует штатный `VeilwardUiGlyph` с авторскими спрайтами из каталога. Порядок значков берётся из `TowerRecipe.Active`. При `MissingPartner` только отсутствующая стихия получает прозрачность 38%. Плюс выводится текущим шрифтом в золотом цвете панели. Новых источников графики, внешних лицензий и изменений импорта нет. При первом выборе башни UI создаётся заново из компонентов сцены. В Play Mode проверены текстуры значков, видимость текста, размеры, расположение и переходы между строками. [Ограничение трёх строк и план HYBRID.2](../../../TECH_DESIGN.md#hybrid1--правила-новых-сессий).

### Воспроизведение

macOS arm64, Unity 6000.3.28f1, build target iOS, Burst compilation отключена. Запуски последовательные в одном checkout. Точные параметры в [скрипте запуска](../tests/run). EditMode выполняется в batchmode с nographics, PlayMode в графическом Editor. Сгенерированные редактором изменения материалов, профиля и сериализации сцен исключаются из diff.

```bash
D=TestResults/HYBRID.1
R=$D/p2
mkdir -p "$R"
cp Docs/review/HYBRID.1/tests/run "$R/unity"
bash "$R/unity" Paired edit -testFilter HybridBalanceTests.IsolatedNeighborMoves
VEILWARD_HYBRID="$PWD/$R/capture" bash "$R/unity" Record play -testFilter HybridPanelTests
bash "$R/unity" EditMode edit
bash "$R/unity" PlayMode play
# Для первого запуска в пустом каталоге берём сохранённый слот без замены существующего файла.
mkdir -p "$D/cold"
cp -n Docs/review/HYBRID.1/tests/wave-checkpoint-v1.json "$D/cold/"
cmp "$D/cold/wave-checkpoint-v1.json" Docs/review/HYBRID.1/tests/wave-checkpoint-v1.json
shasum -a 256 "$D/cold/wave-checkpoint-v1.json" > "$R/old-slot.sha256"
VEILWARD_HYBRID_COLD=read bash "$R/unity" Cold play -testFilter HybridPanelTests.ResumeEvolutionFromDisk
shasum -a 256 -c "$R/old-slot.sha256"
for name in Paired Record Cold EditMode PlayMode; do
  python3 Scripts/verify_unity_test_results.py "$R/$name.xml" || exit 1
done
cmp "$D/isolated.csv" Docs/review/HYBRID.1/P2/isolated.csv
cmp "$D/isolated-waves.csv" Docs/review/HYBRID.1/P2/isolated-waves.csv
ffmpeg -v error -framerate 15 -i "$R/capture/frames/%04d.jpg" -c:v libx264 -preset medium -crf 17 -pix_fmt yuv420p -movflags +faststart -y "$R/evolution.mp4"
./Scripts/run-static-checks.sh
python3 Scripts/tests/test_ios_export.py
python3 Scripts/tests/test_android_export.py
git diff --check origin/main
```

## NOT VERIFIED / BLOCKED

Чувствительность измерена в детерминированных расстановках Святилища v5 без Печати. Пользовательская статистика и предлагаемые варианты коррекции баланса не проверялись. Четвёртая строка и новые семейства остаются в HYBRID.2. Проверка на физическом устройстве отложена до общей prerelease QA #53/#54/#55. APK, выпуск и merge не выполнялись.
