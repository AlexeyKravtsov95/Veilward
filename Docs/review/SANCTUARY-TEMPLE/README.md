# Храм Святилища

[Цельная рисованная версия и эскиз](rework/README.md) · [Предыдущая версия фронтона и входа](facade/README.md)

База `20278ca` после [#180](https://github.com/AlexeyKravtsov95/Veilward/pull/180). Unity 6000.3.28f1, macOS 27.0.1 (26A434), arm64, Metal и iOS как активная платформа редактора. [Спецификация](../../SANCTUARY_TEMPLE.md) · [Референс первого острова](https://chatgpt.com/library?file_id=libfile_70ffaddd374c819189cb056fc340c6d1&account_id=personal)

## VERIFIED

### Два кадра Unity Play Mode

| Карта кампании · выбрано Святилище | Бой · первая волна у Сердца |
| --- | --- |
| [![Святилище на карте](frames/campaign.webp)](frames/campaign.webp) | [![Враги идут по дороге к храму](frames/battle.webp)](frames/battle.webp) |

На обоих кадрах видны загнутые карнизы над красными стойками, парные янтарные фонари и кристалл в открытом проёме. Кампания использует существующий рисунок первого острова. В бою ступени подходят к финальному отрезку дороги с запада. Враги проходят оба поворота и достигают прежнего финиша `(5, 2)`.

### Сравнение со свежим main

| Один ракурс, штатный свет и масштаб | До | После |
| --- | --- | --- |
| Карта кампании | [Кадр](frames/before-campaign.webp) | [Кадр](frames/campaign.webp) |
| Первая волна у Сердца | [Кадр](frames/before-battle.webp) | [Кадр](frames/battle.webp) |
| Стык дороги | [Крупный план](frames/before-road-join.webp) | [Крупный план](frames/road-join.webp) |
| Подготовка волны | [Кадр](frames/before-preparation.webp) | [Кадр](frames/preparation.webp) |

Основная пара и сравнения сняты в 1637×913, RU. Крупные планы вырезаны из Game View с той же камерой. WebP сжат без потерь. [Импульс при потере одного ОЗ](frames/leak.webp) · [Короткий ролик подхода и импульса](frames/approach.mp4) · [Башня на соседней площадке](frames/neighbor-tower.webp) · [Контроль окружения Моста](frames/bridge-control.webp)

Дополнительная проверка пагинации и зазора храма до HUD в подготовке волны.

| Профиль | Карта | Подготовка волны |
| --- | --- | --- |
| 20:9 · 1600×720 | [Кадр](frames/20x9-campaign.webp) | [Кадр](frames/20x9-preparation.webp) |
| 16:10 · 1600×1000 | [Кадр](frames/16x10-campaign.webp) | [Кадр](frames/16x10-preparation.webp) |

### Импорт и регрессии

- Blender → FBX → Blender сохранил метровый масштаб, pivot на уровне дороги и габариты. В обеих сетках проверена длина нормалей. В модели 2 856 треугольников, один набор UV и один материал с атласом 512×512. Unity импортировал FBX с конвертацией осей и ссылкой на Universal Render Pipeline/Unlit. [Исходники, происхождение и пересборка](../../../ArtSource/Blender/SanctuaryTemple/README.md) · [Roundtrip](reports/Blender-Roundtrip.txt)
- В Play Mode проверены переход с карты в первую миссию, ссылки храма и оригинального спрайта Сердца, два поворота маршрута, финиш, стартовые 20 ОЗ и 150 золота, потеря одного ОЗ и визуальный импульс. Полный suite проверяет доступность четырёх клеток рядом с Сердцем, управление башнями, паузу и Continue.
- Мост запускается со своим Сердцем и 12 ОЗ. Карта использует прежние фон и координаты узлов. Пагинация вынесена в нижний левый угол, заголовок и кнопки помещаются с боковыми отступами узкого Android-профиля `1920×1080`. Название выбранного Святилища показано на панели выбора, освобождая вид на его ступени.

### Результаты проверок

| Проверка | Результат |
| --- | --- |
| Static | **38/38**, проверены версия Unity, пакеты, `.meta`, GUID и сборки. [Отчёт](reports/Static.txt) |
| EditMode | **1502/1502**, без пропусков. [XML](reports/EditMode.xml.gz) |
| Целевой PlayMode | **3/3**, маршрут к храму и импульс, соседняя башня, контроль Моста. Прогон включает 20:9 и 16:10. [XML](reports/Profiles.xml.gz) |
| Проверка diff | `git diff --check origin/main` прошла. |

### Команды

```bash
report="$PWD/TestResults/SANCTUARY-TEMPLE"
editor=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
mkdir -p "$report"
"$editor" -batchmode -nographics -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation \
  -runTests -testPlatform EditMode -testResults "$report/Reviewed-EditMode.xml" -logFile "$report/Reviewed-EditMode.log"
run_play() {
  caffeinate -dis "$editor" -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation \
    -runTests -testPlatform PlayMode -screen-width 1600 -screen-height 900 "$@"
}
VEILWARD_TEMPLE_CAPTURE_DIR="$report/reviewed-after" VEILWARD_TEMPLE_CLIP_DIR="$report/reviewed-clip" \
  run_play -testResults "$report/Reviewed-PlayMode.xml" -logFile "$report/Reviewed-PlayMode.log"
VEILWARD_TEMPLE_CAPTURE_DIR="$report/reviewed-profiles" VEILWARD_TEMPLE_CAPTURE_PROFILES=1 \
  run_play -testFilter SanctuaryTemplePlayModeTests -testResults "$report/Reviewed-Profiles.xml" -logFile "$report/Reviewed-Profiles.log"
python3 Scripts/verify_unity_test_results.py "$report/Reviewed-EditMode.xml"
python3 Scripts/verify_unity_test_results.py "$report/Reviewed-PlayMode.xml" # FAIL четырёх аудиопроверок
python3 Scripts/verify_unity_test_results.py "$report/Reviewed-Profiles.xml"
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
git diff --check origin/main
```

Базовые кадры получены тем же оконным прогоном на `20278ca` с тестом захвата до добавления проверок новой модели. [Базовый PlayMode XML](reports/Baseline-PlayMode.xml.gz) В ролике показана штатная игра с дискретным шагом симуляции. Все кадры ролика сняты из Game View.

## NOT VERIFIED / BLOCKED

Полный PlayMode на финальной версии дал **251/255**, четыре ошибки аудиотайминга, без пропусков и неопределённых результатов. Эти же четыре теста упали при повторе на ветке и на `20278ca` в том же checkout. Три проверки на базе показали нулевой прогресс воспроизведения, одна вышла за пределы ожидаемого crossfade. В macOS встроенный `afplay` завершился с `AudioQueueStart failed (-66681)`. [Полный PlayMode XML](reports/PlayMode.xml.gz) · [Повтор на ветке](reports/Audio-Retry.xml.gz) · [Контроль на main](reports/Audio-Baseline.xml.gz) · [Системная проверка](reports/System-Audio.txt)

Финальное дизайн-ревью и измерения производительности на физическом iPhone отложены до общего прохода prerelease QA. [#53](https://github.com/AlexeyKravtsov95/Veilward/issues/53) · [#54](https://github.com/AlexeyKravtsov95/Veilward/issues/54) · [#55](https://github.com/AlexeyKravtsov95/Veilward/issues/55)
