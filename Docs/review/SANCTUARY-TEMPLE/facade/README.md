# Фронтон и вход храма Святилища

Уточнение для PR #181 от `d5b6e3d`. Референс — первый остров утверждённой [ночной карты кампании](https://chatgpt.com/library?file_id=libfile_70ffaddd374c819189cb056fc340c6d1&account_id=personal). [Спецификация](../../../SANCTUARY_TEMPLE.md) · [Предыдущие кадры и проверки](../README.md)

## Два кадра Unity Play Mode

| Карта кампании · выбрано Святилище | Бой · первая волна у Сердца |
| --- | --- |
| [![Храм на первом острове](frames/campaign.webp)](frames/campaign.webp) | [![Враги идут по плитам к ступеням и кристаллу](frames/battle.webp)](frames/battle.webp) |

На карте остаётся узнаваемый высокий фронтон исходной иллюстрации. В бою поднят пик фасадного ската, а парные стойки и фонари обрамляют вход со стороны дороги. Проступь продолжает последние плиты по ширине и цвету. Ступени поднимаются к каменной площадке с кристаллом. Точка финиша врагов — `(5, 2)`.

| Проверка ракурса | До | После |
| --- | --- | --- |
| Дорога в бою | [Штатный кадр](../frames/battle.webp) | [Штатный кадр](frames/battle.webp) |
| Последние плиты, ступени и проём | [Крупный план](../frames/road-join.webp) | [Крупный план](frames/road-join.webp) |
| Крыша при подготовке волны | [Штатный кадр](../frames/preparation.webp) | [Штатный кадр](frames/preparation.webp) |

Основная пара и сравнения сняты в 1637×913, RU, Unity 6000.3.28f1, macOS 27.0.1, arm64, Metal, активная платформа iOS. Крупный план — вырезка из того же Game View. [Подготовка на 20:9](frames/20x9-preparation.webp) · [Подготовка на 16:10](frames/16x10-preparation.webp) · [Импульс при прорыве](frames/leak.webp) · [Ролик подхода и прорыва](frames/approach.mp4) · [Соседняя башня](frames/neighbor-tower.webp)

## VERIFIED

Модель пересобрана из [Blender source](../../../../ArtSource/Blender/SanctuaryTemple/README.md). Габарит по высоте вырос с 2,458 до 2,751 м. В модели 2 672 треугольника, один UV-набор и один материал с атласом 512×512. Проверены единицы, pivot, длина нормалей и габариты после roundtrip, ссылки импортированного FBX и материала, высота модели, перепад между последними плитами и нижней проступью, совпадение обеих кромок по ширине. [Roundtrip](reports/Blender-Roundtrip.txt)

| Проверка | Результат |
| --- | --- |
| Static | **38/38**, версия Unity, пакеты, `.meta`, GUID и сборки. [Отчёт](reports/Static.txt) |
| EditMode | **1502/1502**, без пропусков. [XML](reports/EditMode.xml.gz) |
| PlayMode | **255/255**, без пропусков. Четыре аудиопроверки из предыдущего отчёта прошли. [XML](reports/PlayMode.xml.gz) |
| Целевой PlayMode | **3/3**, в том числе кадры 20:9 и 16:10. [XML](reports/Profiles.xml.gz) |
| Проверка diff | `git diff --check` прошла. |

### Команды

```bash
report="$PWD/TestResults/SANCTUARY-FACADE"
editor=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
blender -b -t 4 --python-exit-code 1 --python ArtSource/Blender/SanctuaryTemple/build_temple.py
blender -b -t 4 --python-exit-code 1 --python ArtSource/Blender/SanctuaryTemple/verify_temple.py
caffeinate -dis "$editor" -batchmode -nographics -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation \
  -runTests -testPlatform EditMode -testResults "$report/EditMode.xml" -logFile "$report/EditMode.log"
run_play() {
  caffeinate -dis "$editor" -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation \
    -runTests -testPlatform PlayMode -screen-width 1600 -screen-height 900 "$@"
}
VEILWARD_TEMPLE_CAPTURE_DIR="$report/after" VEILWARD_TEMPLE_CLIP_DIR="$report/clip" \
  run_play -testResults "$report/PlayMode.xml" -logFile "$report/PlayMode.log"
VEILWARD_TEMPLE_CAPTURE_DIR="$report/profiles" VEILWARD_TEMPLE_CAPTURE_PROFILES=1 \
  run_play -testFilter SanctuaryTemplePlayModeTests -testResults "$report/Profiles.xml" -logFile "$report/Profiles.log"
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
git diff --check
```

## NOT VERIFIED / BLOCKED

Финальное дизайн-ревью и измерения производительности на физическом iPhone отложены до общего прохода prerelease QA. [#53](https://github.com/AlexeyKravtsov95/Veilward/issues/53) · [#54](https://github.com/AlexeyKravtsov95/Veilward/issues/54) · [#55](https://github.com/AlexeyKravtsov95/Veilward/issues/55)
