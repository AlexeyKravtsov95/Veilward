# «Последняя печать» · приёмка миссии 10

База `2324a3e` после #177. Unity 6000.3.28f1, iOS в Editor, Game View на Metal, macOS 27.0.1 (26A434), arm64. [Спецификация LS-01–04](../../THE_LAST_SEAL.md)

## VERIFIED

### Бой и баланс

У Сердца 16 ОЗ. Игрок начинает с 240 золота и получает 145 за завершённую волну. Страж использует выпущенные параметры Святилища v3 (600 ОЗ, броня 5, скорость 1, урон Сердцу 20, награда 50). Страж и противники его группы обрабатываются общим расписанием и правилами боя.

| Волна | Состав |
| --- | --- |
| 1 | 5 Теней |
| 2 | 6 Теней и 2 Летуна |
| 3 | 9 Роя |
| 4 | 5 бронированных Теней |
| 5 | 12 Роя (такты 0–88, шаг 8) и 5 бронированных Теней (28–316, шаг 72) |
| 6 | 14 Роя (такты 0–91, шаг 7), Страж (104) и 6 Летунов (150–290, шаг 28) |

В обеих расстановках все 17 врагов пятой волны уничтожены. В шестой Летуны обгоняют живого Стража. На финале обе расстановки уничтожают всех 21 противника. Отдельная проверка в EditMode использует выпущенное расписание шестой волны и испытательную башню с сильным уроном. Она убивает Стража до выхода первого Летуна, проверяет сохранение фазы боя и победу только после уничтожения последнего Летуна.

Два прогона используют обычные игровые команды с фиксированным шагом 30 Гц. Действия в каждой строке выполняются слева направо на этапе подготовки. Координаты относятся к осям X и Z. После третьей волны оба прогона открывают Прилив.

| Волна | Ветер → Гроза | Пламя → Пар |
| --- | --- | --- |
| 1 | Ветер (−4, 0), Ветер (−2, 0) | Пламя (−4, 0), Пламя (−2, 0) |
| 2 | Ветер (−1, 0) | Пламя (−4, 0) → II |
| 3 | Ветер (−2, 0) → II | Пламя (0, 0) |
| 4 | Гроза (−2, 2) → II | Пар (−1, 0), Прилив (2, 0) |
| 5 | Гроза (0, 0), Ветер (2, 0) → II | Пар (−1, 0) → II, Пламя (4, 2) |
| 6 | Ветер (2, 0) → III, Гроза (4, 0), Прилив (0, 2) | Пламя (0, 0) → II, Пламя (4, 2) → II, Пар (4, 0), Пар (1, 0) |

В обоих прогонах Печать применяется на такте 391 шестой волны по текущей позиции Стража. Точки в таблице округлены до сотых. «Гроза» использует Прилив на длинном подходе для замедления и продолжительного обстрела. «Пар» теряет 11 ОЗ на первых трёх волнах и удерживает оставшиеся 5 ОЗ.

| Расстановка | Центр Печати | ОЗ Стража до и после Печати | Победа на такте | ОЗ Сердца | Звёзды |
| --- | --- | --- | --- | --- | --- |
| Гроза | (0,52; 1,00) | 320 → 205 | 497 | 16 | 3 |
| Пар | (1,01; 1,00) | 274 → 159 | 437 | 5 | 1 |

При первом испытании Страж доходил до Сердца в обеих расстановках. Проверочный вариант с тем же финальным применением Печати, но без последнего Прилива для «Грозы» и без второго Пара в центре для «Пара», оставлял Стражу 105 и 68 ОЗ соответственно. Поиск перебирал до двух покупок или улучшений на девяти свободных либо занятых клетках, с продажей первой башни или без неё. Принятые расстановки обходятся без продаж. [Журнал тактов, золота и утечек](runs.txt) · [Подготовка «Грозы»](storm-wave-six.json) · [Подготовка «Пара»](steam-wave-six.json) · [Вариант до подбора последней башни](reports/BalanceTrial.xml.gz)

### Кампания и сейвы

Проверены заблокированный узел 10, открытие по сохранённому рекорду «Алых врат» и по Victory из резервного боевого слота, а также «Следующая миссия» после реальной победы в девятой миссии. Финальный результат показывает 30/30 на профиле с 27 звёздами за первые девять миссий и 28/30 в прогоне с одной звездой. Кнопка карты открывает вторую страницу с выбранным узлом 10. Удаление боевого слота и поражение после Retry сохраняют отметку кампании. Первая иллюстрация открывается за 6 звёзд.

Первый процесс Unity записывает подготовку шестой волны в `last-seal-v1`. Второй запускает Bootstrap и нажимает штатное «Продолжить». Проверяются побайтное совпадение файла до начала боя и все поля DTO, затем победа на три звезды, Retry с пустым полем первой волны и очистка боевого слота. Третий процесс через Bootstrap читает 30/30 и «Кампания пройдена» из профиля без боевого слота.

### Кадры Play Mode

| Состояние | 20:9 EN | 20:9 RU | 16:10 EN | 16:10 RU |
| --- | --- | --- | --- | --- |
| Страница 2 после #177 | [кадр](../CRIMSON-GATE/frames/20x9-en-page-2.webp) | [кадр](../CRIMSON-GATE/frames/20x9-ru-page-2.webp) | [кадр](../CRIMSON-GATE/frames/16x10-en-page-2.webp) | [кадр](../CRIMSON-GATE/frames/16x10-ru-page-2.webp) |
| Страница 2 с узлами 7–10 | [кадр](frames/20x9-en-page-2.webp) | [кадр](frames/20x9-ru-page-2.webp) | [кадр](frames/16x10-en-page-2.webp) | [кадр](frames/16x10-ru-page-2.webp) |
| Предупреждение Стража | [кадр](frames/20x9-en-warning.webp) | [кадр](frames/20x9-ru-warning.webp) | [кадр](frames/16x10-en-warning.webp) | [кадр](frames/16x10-ru-warning.webp) |
| Страж в бою | [кадр](frames/20x9-en-boss.webp) | [кадр](frames/20x9-ru-boss.webp) | [кадр](frames/16x10-en-boss.webp) | [кадр](frames/16x10-ru-boss.webp) |
| Завершение кампании | [кадр](frames/20x9-en-result.webp) | [кадр](frames/20x9-ru-result.webp) | [кадр](frames/16x10-en-result.webp) | [кадр](frames/16x10-ru-result.webp) |

[Общий вид](frames/battle-preparation.webp) · [Стык у ворот](frames/battle-gate-joint.webp) · [Стык у Сердца](frames/battle-heart-joint.webp) · [Рой и броня на пятой волне](frames/wave-five-mixed.webp) · [Результат «Пара»](frames/steam-result.webp) · [Карта после победы](frames/after-return-page-2.webp)

В штатной камере светлая дорога отделяется от холодного плато. Узкий поворот виден между воротами и рядом башен. На подходе Страж выделяется крупным красно-оранжевым силуэтом и шкалой; во время залпа башни и вспышки закрывают часть нижнего контура. Проверки лучами через каждые 0,05 единицы подтверждают сплошную дорогу и положение 13 площадок вне дороги и декора. Координата узла 10 — (0,53; 0,35). Проверены подписи, выбор, зоны тапа и сохранение координат после `Rebuild Campaign Menu` и `Rebuild Player UI`.

Плато, откос, маршрут, обломки и колоннада собираются штатным генератором VEILWARD. Использованы текстуры, ворота и Сердце концепта A, фон концепта B, каменные фонари и форма скалы из «Алых врат». Фиолетовый Разрыв использует существующий URP Unlit. Рабочий референс — описание святилища у раскрытого Разрыва, поворота и подхода к Сердцу. [Происхождение базовых ассетов](../../../ArtSource/InkAndLanterns/Battlefield/PROVENANCE.md)

### Quality Gates

- Static **38/38**, проверка версии Unity, пакетов, соответствия `.meta`, GUID и сборок. [Static](reports/Static.txt)
- Полный EditMode **1501/1501**, включая REG214, контроль завершения после гибели Стража и проверки координат при обеих пересборках. [EditMode](reports/EditMode.xml.gz)
- Полный графический PlayMode **249/249**, целевой с кадрами **19/19**, отдельные процессы записи, Continue и проверки завершённого профиля **1/1 каждый**. Все итоговые XML имеют ноль падений, пропусков и неопределённых результатов. [PlayMode](reports/PlayMode.xml.gz) · [Целевой](reports/Focused.xml.gz) · [Запись](reports/Write.xml.gz) · [Continue](reports/Continue.xml.gz) · [Завершённый профиль](reports/Completed.xml.gz)
- `IosBuild.ValidateProject` проверил сцены, конфигурации и ссылки. Две последовательные пересборки дали **30/30** побайтных совпадений, включая обе сцены. `git diff --check origin/main` прошёл. [Пересборка](roundtrip.txt) · [Контрольные суммы](rebuild.sha256)

### Воспроизведение

```bash
results="$PWD/TestResults/LastSeal"
mkdir -p "$results"

for run in Rebuild RebuildAgain; do
  unity run . --log-file "$results/$run.log" --no-tail -- \
    -nographics -buildTarget iOS -executeMethod Veilward.Editor.BattleSceneBuilder.RebuildLastSealMission
  shasum -c Docs/review/THE-LAST-SEAL/rebuild.sha256
done
awk '{print $2}' Docs/review/THE-LAST-SEAL/rebuild.sha256 | tar -cf "$results/generated-assets.tar" -T -

unity run . --log-file "$results/Validate.log" --no-tail -- \
  -nographics -buildTarget iOS -executeMethod Veilward.Editor.IosBuild.ValidateProject

run_play() {
  local name="$1" restart_root="$2" capture="$3"
  shift 3
  local battle="" map=""
  if [[ "$capture" == yes ]]; then
    battle="$results/battle"
    map="$results/map"
  fi
  caffeinate -disu open -W -a "/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app" \
    --env "VEILWARD_LAST_SEAL_CAPTURE_DIR=$battle" \
    --env "VEILWARD_LAST_SEAL_MAP_CAPTURE_DIR=$map" \
    --env "VEILWARD_LAST_SEAL_RESTART_ROOT=$restart_root" \
    --args -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation -runTests -testPlatform PlayMode \
    -testResults "$results/$name.xml" -logFile "$results/$name.log" -screen-width 1600 -screen-height 900 "$@"
  python3 Scripts/verify_unity_test_results.py "$results/$name.xml"
}

profile="$(mktemp -d "$results/restart.XXXXXX")"
run_play Focused "" yes -testFilter 'LastSealMissionPlayModeTests|CampaignMapPlayModeTests|CrimsonGateMissionPlayModeTests'
run_play Write "$profile" no -testFilter LastSealMissionPlayModeTests.Restart_WritePreparationBeforeFinal
run_play Continue "$profile" no -testFilter LastSealMissionPlayModeTests.Restart_ContinuesExactPreparationAndFinishes
run_play Completed "$profile" no -testFilter LastSealMissionPlayModeTests.Restart_CompletedRecordWithoutCombatSlot
run_play PlayMode "" no

tar -xf "$results/generated-assets.tar"
unity test . --mode EditMode --output "$results/EditMode.xml" -- \
  -nographics -buildTarget iOS -logFile "$results/EditMode.log"
python3 Scripts/verify_unity_test_results.py "$results/EditMode.xml"
tar -xf "$results/generated-assets.tar"
shasum -c Docs/review/THE-LAST-SEAL/rebuild.sha256

PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
git diff --check origin/main
```

Контрольные байты сцен и материалов восстановлены из результатов повторной сборки после сериализации в графическом Editor и тестов сборщиков. Крупные планы вырезаны из кадров штатной камеры. PNG перекодированы командой `cwebp -q 88 -m 6`.

## NOT VERIFIED / BLOCKED

Финальное дизайн-ревью и измерения на физическом iPhone отложены до prerelease QA #53/#54/#55. Художественная приёмка отдельного референса «Последней печати» ожидает просмотра владельцем.
