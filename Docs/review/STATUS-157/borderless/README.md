# Значки статусов и реакций без рамок (#157)

[После диагностики фокуса полный PlayMode прошёл 185/185](../playmode-focus/README.md). Ниже сохранены исходные результаты художественной ревизии.

Владелец одобрил Burn и Wet без рамок после сравнения на Honor 16:10. В финальном варианте тот же приём применён к Gust, Crack, Steam и Storm. База сравнения — `b5bf5526eb0997958ee5b8abc1dfbe49487aefea` с компактными плашками. Пробная пара — `a52f1bcfeb059ba61462968ecbbe05238a7e6111`, проверенная финальная реализация — `3594d72769a9fb45e3eefb0b3d3ed0834cb6b8d7`.

## VERIFIED

| Сценарий | Штатный Game View 1600×1000 |
| --- | --- |
| Выбор направления | [Пробные Burn и Wet до и после, фрагменты 1:1](burn-wet-pilot-1600x1000.png) |
| Одиночная Тень | [Пара на светлой дороге](single-shade-1600x1000.png) |
| Плотная группа | [Пара над полосами HP на фоне травы](dense-shades-1600x1000.png) |
| HUD Стража | [Пара на тёмном фоне HUD](warden-burn-wet-1600x1000.png) |
| Все эффекты и реакции | [Четыре состояния Тени и HUD Стража, фрагменты 1:1](all-effects-1600x1000.png) |

Телефонный контроль 20:9 из исходной приёмки #157, та же плотная группа Теней — [1600×720 до](dense-shades-1600x720-before.png) · [1600×720 после](dense-shades-1600x720-after.png).

Кадры сняты из сохранённой `Battle` со штатными камерой и освещением. Fixture задаёт эффекты, приоритеты, интервалы и позиции для воспроизводимого сравнения. Полные PNG сохраняют игровой масштаб. [Девять секунд Play Mode](borderless-play-mode.mp4) показывают движение плотной группы с Burn/Wet, затем четыре зафиксированных состояния HUD Стража. Video H.264, 1600×1000, 108 кадров при 12 кадрах/с. Контроль MainMenu попиксельно совпал с базой на 1600×720 и 1600×1000.

У всех шести символов сохранены прежние векторные контуры, цвет и размеры. Общая подложка снята. Тень построена по маске каждого символа и смещена вниз на 2 px на слайсе 68×68. Общий атлас используется над Тенями и на тёмном HUD Стража. Сцены, префабы, два слота, привязка к HP и порядок эффектов используют прежние ссылки и логику. [Проверка атласа](atlas-audit.json) подтверждает попиксельное совпадение Burn и Wet с одобренным вариантом и изменения только внутри шести слайсов. TextureImporter, GUID, fileID и карта нарезки совпадают с базой. Повторный запуск генератора с CairoSVG 2.9.0 и Pillow 12.3.0 воспроизвёл PNG побайтно.

## Результаты

| Проверка | Итог | Прошло | Failed | Skipped | Inconclusive |
| --- | --- | ---: | ---: | ---: | ---: |
| Static и проверки проекта | PASS | 38/38 | 0 | 0 | 0 |
| Полный EditMode | PASS | 1464/1464 | 0 | 0 | 0 |
| Целевой PlayMode с кадрами и видео | PASS | 27/27 | 0 | 0 | 0 |
| Изолированный повтор ввода | PASS | 7/7 | 0 | 0 | 0 |
| Изолированный повтор VFX | PASS | 1/1 | 0 | 0 | 0 |
| Полный PlayMode с фокусом Game View | FAIL | 178/185 | 7 | 0 | 0 |
| Полный PlayMode с Unity на переднем плане | FAIL | 178/185 | 7 | 0 | 0 |

В обоих полных прогонах упали шесть сценариев синтетического касания. В первом также упал сценарий #133 на выборе стартовой стихии. Во втором упала проверка движения гибридных атак `Vfx1C03`. Все восемь проверок прошли изолированно на той же ревизии. [Имена проверок, результаты и SHA-256](results.json).

## Команды

Unity 6000.3.28f1, macOS 27.0.1 arm64, Android Editor target, Metal и Mobile URP.

```sh
out="$PWD/TestResults/Issue157-Borderless"
editor=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
mkdir -p "$out"
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
python3.12 ArtSource/UI/InkAndLanterns/render.py
"$editor" -projectPath "$PWD" -buildTarget Android -runTests -testPlatform PlayMode \
  -testResults "$out/PlayMode.xml" -logFile "$out/PlayMode.log"
python3 Scripts/verify_unity_test_results.py "$out/PlayMode.xml"  # итог полного прогона приведён ниже
"$editor" -batchmode -nographics -projectPath "$PWD" -buildTarget Android -runTests \
  -testPlatform EditMode -testResults "$out/EditMode.xml" -logFile "$out/EditMode.log"
for report in capture EditMode input-control vfx-control; do
  python3 Scripts/verify_unity_test_results.py "$out/$report.xml"
done
git diff --check origin/main HEAD
```

Для захвата кадров и видео временно применён [патч тестового захвата](clip-driver.patch). Установлены `VEILWARD_STATUS_BADGE_CAPTURE_DIR="$out/after"` и `VEILWARD_STATUS_BADGE_CLIP_DIR="$out/clip-frames"`. Выполнен указанной командой PlayMode с `-testFilter 'TecnoBattleUiPlayModeTests|ProductionUiPlayModeTests|ArtReadabilityPlayModeTests|BattleReactionPlayModeTests'` и выходным отчётом `capture.xml`. Capture-патч убран после прогона. Для первых трёх секунд ролика между соседними кадрами выполнялись два фиксированных шага симуляции. Остальные части показывают зафиксированные состояния HUD. PNG объединены через FFmpeg `concat` с последовательностью `dense-shades`, `warden-burn-wet`, `warden-gust-crack`, `warden-steam`, `warden-storm`. Проверены размеры, число кадров и полное декодирование `ffmpeg -nostdin -v error -xerror -i borderless-play-mode.mp4 -f null -`.

Для полного PlayMode временный [Editor helper](Issue157GameViewFocus.cs) переводит фокус на штатный Game View при входе в Play Mode. Для `PlayMode-foreground.xml` дополнительно активирован PID редактора через [`NSRunningApplication`](gameview-app-focus.swift) после записи маркера о фокусе в логе. Frontmost application проверено по PID редактора. Исходники игры, тела тестов и параметры Input System при этом не менялись. Helper убран для EditMode и изолированного прогона. Прогоны проходили последовательно в одном checkout. Тестовая пересериализация восстановлена из коммита.

## NOT VERIFIED / BLOCKED

- Honor 16:10 проверен в Unity Editor. Проверка на устройствах отложена до общей QA #53/#54/#55.
- Полный PlayMode остаётся красным. Причина сбоев ввода и VFX в полном наборе не установлена.
