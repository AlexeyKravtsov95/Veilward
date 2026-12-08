# Компактные значки статусов и реакций (#157)

[Итоговая ревизия без рамок после одобрения владельца](borderless/README.md). Ниже сохранены кадры и результаты первой ревизии с подложкой.

База сравнения — `248426b70c508007dafd862b1f41626867f020ea`, merge PR #156. Проверенная реализация — `2084cbab35e11d7e528e523e791050fcd736f9f3`. Регрессии описаны в [REGRESSION.md](../../REGRESSION.md#компактные-значки-статусов-и-реакций-157).

## VERIFIED

| Профиль Game View | Плотная группа Теней, до и после | HUD Стража, до и после |
| --- | --- | --- |
| Телефон 1600×720 (20:9) | [До](dense-1600x720-before.png) · [После](dense-1600x720-after.png) · [Фрагмент 1:1](dense-detail-1600x720.png) | [Четыре состояния 1:1](warden-1600x720.png) |
| Планшет 1600×1000 (16:10) | [До](dense-1600x1000-before.png) · [После](dense-1600x1000-after.png) · [Фрагмент 1:1](dense-detail-1600x1000.png) | [Четыре состояния 1:1](warden-1600x1000.png) |

Кадры сняты через `ScreenCapture.CaptureScreenshotAsTexture` в Play Mode с сохранённой сценой `Battle`, штатной камерой и освещением. До и после использованы одинаковые координаты, состояние HP и набор эффектов. Тестовые сценарии задают позиции, статусы и события реакций, чтобы сравнить одинаковые состояния. Тест проверяет видимую пару Burn/Wet на сдвинутой полосе HP, геометрию свободных слотов, скрытие пар в тесном стеке и порядок всех шести символов в HUD Стража. На [контрольном кадре MainMenu](control-main-menu-1600x720.png) другой потребитель общего атласа. Сравнение декодированных кадров MainMenu дало ноль изменённых пикселей на обоих профилях.

[Шесть секунд Game View](battle-status-landscape.mp4) показывают плотную группу Теней и HUD Стража на планшетном профиле. Первые три секунды показывают продвижение Теней с Burn и Wet, следующие три — зафиксированный HUD Стража. Для движения использованы фиксированные шаги симуляции между кадрами.

В генераторе общий контур сужен с 2,5 до 1,5 px на векторном поле 68×68. Внешний размер непрозрачной части уменьшен, заливка стала полупрозрачной. Burn читается по наклонённому раздвоенному контуру и тёплой палитре, Wet — по симметричной холодной капле. Исходник и способ воспроизведения находятся в [ArtSource](../../../ArtSource/UI/InkAndLanterns/README.md).

Повторный запуск `python3.12 ArtSource/UI/InkAndLanterns/render.py` с CairoSVG 2.9.0 и Pillow 12.3.0 воспроизвёл SHA‑256 `1f094db51f7179b966d3669b72417c73fe2e0d3d795d3fdc25adf2fb38505e59` для `InkUi.png`. Атлас 1024×512, `.meta` и `slices.json` сверены с базой. Меняются пиксели только внутри шести существующих слайсов. GUID, fileID, настройки импорта и ссылки сохранённых сцен и префабов совпадают. Unity импортировал атлас, оба потребителя отрисовали спрайты.

## Результаты

| Проверка | Итог | Прошло | Failed | Skipped | Inconclusive |
| --- | --- | ---: | ---: | ---: | ---: |
| Static и проверки проекта | PASS | 38/38 | 0 | 0 | 0 |
| Полный EditMode | PASS | 1464/1464 | 0 | 0 | 0 |
| Целевой PlayMode с кадрами | PASS | 26/26 | 0 | 0 | 0 |
| Целевой PlayMode для видео | PASS | 2/2 | 0 | 0 | 0 |
| Полный PlayMode, повтор на том же коммите | PASS | 184/184 | 0 | 0 | 0 |
| Полный PlayMode на базе после #156 | PASS | 184/184 | 0 | 0 | 0 |
| Первый полный PlayMode | FAIL | 178/184 | 6 | 0 | 0 |

Первый полный прогон остановил шесть сценариев на выборе клетки синтетическим касанием в кампании и обучении. Эти шесть сценариев на базе прошли изолированно 6/6. Полный контроль на базе и повтор на том же коммите #157 прошли целиком. Причина первого сбоя не установлена. Результаты и контрольные суммы записаны в [results.json](results.json).

## Команды

Unity 6000.3.28f1, macOS 27.0.1 arm64, Android Editor target. Графический PlayMode запускался на Metal с Mobile URP.

```sh
out="$PWD/TestResults/Issue157"
editor=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
mkdir -p "$out"
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
"$editor" -batchmode -nographics -projectPath "$PWD" -buildTarget Android -runTests \
  -testPlatform EditMode -testResults "$out/EditMode.xml" -logFile "$out/EditMode.log"
for report in PlayMode PlayMode-repeat; do
  "$editor" -projectPath "$PWD" -buildTarget Android -runTests -testPlatform PlayMode \
    -testResults "$out/$report.xml" -logFile "$out/$report.log"
done
VEILWARD_STATUS_BADGE_CAPTURE_DIR="$out/after" "$editor" -projectPath "$PWD" -buildTarget Android -runTests \
  -testPlatform PlayMode -testFilter 'TecnoBattleUiPlayModeTests|ProductionUiPlayModeTests|ArtReadabilityPlayModeTests|BattleReactionPlayModeTests' \
  -testResults "$out/after.xml" -logFile "$out/after.log"
for report in before-verified after EditMode PlayMode-repeat main-PlayMode; do
  python3 Scripts/verify_unity_test_results.py "$out/$report.xml"
done
git diff --check origin/main HEAD
```

Для кадров «до» те же тесты выполнялись со штатным `InkUi.png` из базы и фильтром `DenseShadesUseProductionHealthAndStatusViews|UiRework2_WardenBadgesUseCurrentOwnerAndBlockWorldInputAtUnchangedHp|UiRework102_DecoratedControlsReceivePointerAndModalBlocksWorld`. Ревизия и тесты использовали один checkout. После прогонов обратимая сериализация Unity была восстановлена из коммита.

Полный контроль на базе использовал ту же команду PlayMode с именем отчёта `main-PlayMode`. Для изолированного контроля `main-input-control` фильтр собран из имён шести упавших проверок в `results.json`.

### Запись видео

Для записи использован временный [патч тестового захвата](clip-driver.patch) поверх проверенного коммита, без изменений игровых ассетов и runtime. В том же checkout тесты `DenseShadesUseProductionHealthAndStatusViews|UiRework2_WardenBadgesUseCurrentOwnerAndBlockWorldInputAtUnchangedHp` запущены с `VEILWARD_STATUS_BADGE_CAPTURE_DIR="$out/motion-captures"` и `VEILWARD_STATUS_BADGE_CLIP_DIR="$out/motion-frames"`. После записи патч убран. Поток H.264 имеет 1600×1000, 12 кадров/с и декодируется целиком.

```sh
ffmpeg -framerate 12 -i "$out/motion-frames/dense-shades/frame-%03d.png" \
  -framerate 12 -i "$out/motion-frames/warden-burn-wet/frame-%03d.png" \
  -filter_complex '[0:v][1:v]concat=n=2:v=1:a=0' -c:v libx264 -crf 20 \
  -pix_fmt yuv420p -movflags +faststart "$out/battle-status-landscape.mp4"
ffmpeg -nostdin -v error -xerror -i "$out/battle-status-landscape.mp4" -f null -
```

## NOT VERIFIED / BLOCKED

- Телефонный и планшетный профили проверены в Unity Editor. Проверка на устройствах отложена до общей QA #53/#54/#55.
- Причина единичного сбоя синтетических касаний в первом полном PlayMode не установлена.
