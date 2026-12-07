# Армиллярная сфера и настил «Обсерватории» · #59

[Критерии приёмки OBS59-01…05](specification.md) · [Мастера Blender, происхождение и экспорт](../../../../ArtSource/Blender/Observatory/README.md)

## Play Mode

Unity 6000.3.28f1, macOS 27.0.1 arm64, Apple M4 Pro / Metal, Mobile RP. Полные PNG 1637×913 сняты в `Battle` штатной игровой камерой. «До» — окружение из `8868951` (merge #154). В обеих сериях выбрана FLAME, координата `(-1,0)` и один и тот же 20-й тик первой волны. Крупные планы вырезаны по одинаковым прямоугольникам и увеличены вдвое.

| Этап | До | После |
| --- | --- | --- |
| Подготовка | [PNG](before-preparation.png) | [PNG](after-preparation.png) |
| Выбор клетки | [PNG](before-selection.png) | [PNG](after-selection.png) |
| Бой | [PNG](before-combat.png) | [PNG](after-combat.png) |
| Сфера крупно | [PNG](before-armillary.png) | [PNG](after-armillary.png) |
| Настил и метки крупно | [PNG](before-terrace.png) | [PNG](after-terrace.png) |

[Святилище](reference-sanctuary.png) и [Мост](reference-bridge.png) показаны в той же фазе как ориентиры по рисунку камня. Светлый песчаник ведёт от ворот к Сердцу. На террасе более тёмный сланец выделяет два прохода и контекстные метки. Основание сферы подхватывает тон острова, а тёплый обод меридиана сохраняет просвет вокруг оси и глобуса. [Четыре секунды первой волны из штатной камеры](combat.mp4).

## VERIFIED

- Графический сценарий проверил старт из меню, выбор и строительство через синтетическое касание Input System на `(-1,0)`, Continue из прерванного боя. Сохранение вернуло нужную карту, башню в центре клетки, золото и HP начала волны. Проверено попадание в штатной проекции всех клеток трёх карт и показ меток по legal build mask.
- Маршрут, центры 15 легальных клеток и интервалы покрытия совпали с `main` после #154. При радиусах 3,0 и 3,4 Flame покрывает соответственно 10,536631 и 15,698252 м пути. У L2 сохраняется окно на дальней прямой. [Байты и интервалы](main-contract.txt).
- Два вызова `Rebuild Observatory Mission` дали одинаковые SHA-256 префаба, затронутых материалов и настроек импорта. Оба Blender-мастера открываются и находят свои атласы по относительному пути. При повторном экспорте в отдельную папку совпали геометрия, UV, нормали и трансформации. Проверены габариты, импорт, один материал на меш, ссылки и отсутствие коллайдеров у декора. Служебные перезаписи сцен, общих материалов и Mobile RP от Unity возвращены к байтам базы. [Контрольные суммы пересборки](rebuild.sha256).
- Static **38/38**, EditMode **1464/1464**, PlayMode **183/183**. В обоих финальных отчётах Unity 0 failed, skipped и inconclusive. `IosBuild.ValidateProject` завершился с кодом 0. В двух ранних полных прогонах были сбои касаний, звука и VFX. Целевой визуальный прогон после доработки прошёл 1/1. Финальный полный PlayMode запущен с целью iOS. [Отчёт и результаты первого прогона](gates.txt).

## Независимое ревью

Каменные швы отведены от свободных меток. Повторный просмотр штатной камеры подтвердил читаемость. [Замеры до и после доработки и решение ревью](review.md).

## Сквозной прогон кампании

После открытия PR #155 чистый профиль дошёл до Victory во всех трёх миссиях через Next Mission. [Результаты, трасса и кадры](campaign/README.md).

## Команды

Запуск из корня проекта. Для повторного экспорта источников использовались Blender 5.3.0 и Pillow 12.3.0.

```bash
unity_editor=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
results=/tmp/veilward-obs59
mkdir -p "$results"

for run in 1 2; do
  unity run "$PWD" --log-file "$results/rebuild-$run.log" --no-tail -- \
    -nographics -executeMethod Veilward.Editor.BattleSceneBuilder.RebuildObservatoryMission
  shasum -a 256 -c Docs/review/MAPS.59/observatory/rebuild.sha256
done
unity run "$PWD" --log-file "$results/project-validation.log" --no-tail -- \
  -nographics -executeMethod Veilward.Editor.IosBuild.ValidateProject
"$unity_editor" -batchmode -nographics -projectPath "$PWD" -runTests -testPlatform EditMode \
  -testResults "$results/EditMode.xml" -logFile "$results/EditMode.log"
"$unity_editor" -projectPath "$PWD" -buildTarget iOS -runTests -testPlatform PlayMode \
  -testResults "$results/PlayMode.xml" -logFile "$results/PlayMode.log" -screen-width 1600 -screen-height 900
python3 Scripts/verify_unity_test_results.py "$results/EditMode.xml"
python3 Scripts/verify_unity_test_results.py "$results/PlayMode.xml"
./Scripts/run-static-checks.sh
git diff --check
```

Контрольный набор «до» снят с изменением только тестового сценария касания и Continue. Для контроля «до» использовался фильтр `Veilward.Tests.PlayMode.MissionVisualPlayModeTests`. Финальный набор «после» снят после доработки по ревью тем же фильтром с `VEILWARD_MAP59_CAPTURE_DIR` и `VEILWARD_MAP59_VIDEO_DIR`. Continue «Обсерватории» проверяется в середине боя. На контрольном маршруте прорыв одновременно завершает волну, после чего Continue штатно открывает WaveComplete.

## NOT VERIFIED / BLOCKED

Финальное дизайн-ревью, реальное касание и показатели производительности на физическом телефоне отложены до общей prerelease QA #53/#54/#55.
