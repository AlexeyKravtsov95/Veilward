# Цельный храм Святилища

Уточнение PR #181 от `191499f`. Референс — первый остров утверждённой [ночной карты кампании](https://chatgpt.com/library?file_id=libfile_70ffaddd374c819189cb056fc340c6d1&account_id=personal). [Спецификация](../../../SANCTUARY_TEMPLE.md) · [Происхождение арта и настройки импорта](../../../../ArtSource/Blender/SanctuaryTemple/README.md)

## Эскиз на игровом кадре

Эскиз сделан поверх штатного кадра до размещения нового храма. На нём проверены пропорции цельного фронтона, тяжёлых опор и лестницы. Синие скаты, тёмно-красные стойки и тёплые фонари связывают силуэт с первым островом. Контактная тень должна соединять основание с островом, а лестница — продолжать последнюю полосу мощения. [Эскиз](frames/paintover.webp) · [Задание ImageGen](PROMPTS.md)

## Два кадра Unity Play Mode

| Первый остров на карте кампании | Святилище · общий кадр боя |
| --- | --- |
| [![Выбрано Святилище](frames/campaign.webp)](frames/campaign.webp) | [![Враги подходят к храму Сердца](frames/battle.webp)](frames/battle.webp) |

Обе красные опоры стоят на каменных башмаках. Свет фонарей входит в рисунок. Существующий кристалл опущен в бирюзовое гнездо резного алтаря. Нижняя ступень накрывает последние плиты, а контактная тень проходит по камню и земле. Отдельная проверка башни снята на соседней площадке.

| Проверка | До | После |
| --- | --- | --- |
| Общий вид боя | [Кадр](../facade/frames/battle.webp) | [Кадр](frames/battle.webp) |
| Мощение и гнездо алтаря | [Стык в прежней версии](../facade/frames/road-join.webp) | [Стык крупнее](frames/road-join.webp) |
| Храм при подготовке волны | [Кадр](../facade/frames/preparation.webp) | [Кадр](frames/preparation.webp) |

Главная пара и сравнения сняты в 1637×913, RU. Unity 6000.3.28f1, macOS 27.0.1, arm64, Metal, активная платформа iOS. Крупный план вырезан из штатного Game View. [Подготовка 20:9](frames/20x9-preparation.webp) · [Подготовка 16:10](frames/16x10-preparation.webp) · [Башня рядом](frames/neighbor-tower.webp) · [Импульс Сердца](frames/leak.webp) · [Ролик прорыва](frames/approach.mp4) · [Контроль окружения Моста](frames/bridge-control.webp)

## VERIFIED

В Unity импортирован RGBA-спрайт с ограничением 1024 px и ASTC 6×6 для iOS и Android. Храм использует существующие материалы спрайтового пайплайна. Контактная тень использует существующую текстуру свечения с тёмным tint. Размещение и активные слои сохранены в сцене `Battle`. После удаления прежнего FBX, его атласа и материала поиск по их GUID в `Assets`, `ProjectSettings` и `Packages` не нашёл ссылок. [Происхождение и пересборка](../../../../ArtSource/Blender/SanctuaryTemple/README.md)

Регрессия проверяет стык нижней ступени с участком дороги и положение нижней грани кристалла в каменном гнезде в проекции штатной камеры. Play Mode проходит путь через оба поворота до `(5, 2)`, подтверждает потерю ОЗ и импульс, строительство на соседней площадке и контрольный запуск Моста. Кампания снята с выбранным Святилищем.

| Проверка | Результат |
| --- | --- |
| EditMode, полный набор | 1502/1502, 0 пропущено · [XML](reports/EditMode.xml.gz) |
| PlayMode, полный набор | 255/255, 0 пропущено · [XML](reports/PlayMode.xml.gz) |
| Прицельный EditMode | 11/11, 0 пропущено · [XML](reports/Focused-EditMode.xml.gz) |
| PlayMode, профили кадра | 3/3, 0 пропущено · [XML](reports/Profiles.xml.gz) |
| Статические проверки | 38/38, версия, пакеты, `.meta`, GUID и сборки прошли · [Лог](reports/Static.txt) |
| Повторная сборка сцены | 7 записей Unity совпали с сохранённой сценой. По одному экземпляру фасада и тени. [Лог](reports/Roundtrip.txt) |
| `git diff --check` | PASS |

В приложенных XML локальные пути нормализованы.

### Команды

```bash
report="$PWD/TestResults/SANCTUARY-REWORK"
editor=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
mkdir -p "$report"
caffeinate -dis "$editor" -batchmode -nographics -quit -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation \
  -executeMethod Veilward.Editor.BattleSceneBuilder.RebuildSanctuaryTemple -logFile "$report/Roundtrip.log"
caffeinate -dis "$editor" -batchmode -nographics -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation \
  -runTests -testPlatform EditMode -testResults "$report/EditMode.xml" -logFile "$report/EditMode.log"
caffeinate -dis "$editor" -batchmode -nographics -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation \
  -runTests -testPlatform EditMode -testFilter BattlefieldHybridEditModeTests \
  -testResults "$report/Focused-EditMode.xml" -logFile "$report/Focused-EditMode.log"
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
