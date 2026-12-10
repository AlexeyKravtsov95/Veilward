# Honor Pad X8a · проверка владельцем

Проверка интерфейса выполняется на установочной APK 318 из [отчёта](README.md). Для замеров используется отдельная сборка `Veilward QA 159` из того же исходного SHA с измерительным стендом #142/#159. Имя пакета `com.veilward.spiritdefense.honor159`, автоматические окна работают в отдельном слоте. Обычная кампания остаётся в `com.veilward.spiritdefense`.

## Ручная приёмка APK 318

1. Разблокировать планшет, включить USB debugging, подтвердить доверие к компьютеру. Включить автоповорот. Установить APK поверх существующей совместимой версии командой `adb install -r`.
2. Открыть кампанию, пройти обе страницы в EN, затем в RU. Повернуть планшет на 180° в запущенной игре. Повторить просмотр обеих страниц, проверить названия и звёзды, тапы по узлам, переключатели страниц и отсутствие перекрытия краями или системной навигацией.
3. Открыть бой на отдельном QA-профиле. Тапнуть по свободной клетке, проверить открытие каталога. Системный Back закрывает каталог, затем ставит бой на паузу. В бою нажать Home, вернуться, нажать Resume и проверить движение врагов и звук музыки, атак и Печати. Принудительно остановить и вновь открыть приложение, нажать Continue и сверить миссию, волну, ОЗ, золото и башни.
4. Повтор #168. Загрузить «Обсерваторию» `observatory-v3` перед W5 с контрольной расстановкой из [чекпойнта](replay/observatory-v3-w5-preparation.json), включить ×1 и начать волну. На ~4,2 с (126-й тик) сделать кадр плотной группы у ворот, затем кадр после её выхода. Сопоставить со [штатной камерой на текущем main](frames/editor-observatory-w5-t126.webp). Отметить, какие полосы сливаются и сохраняется ли их привязка. Чекпойнт предназначен для отдельного QA-слота.

```bash
adb devices -l
SERIAL='<NDL-L09 из adb devices -l>'
APK='Builds/Android/0.1.0-318/veilward-0.1.0-vc318.apk'
PKG='com.veilward.spiritdefense'
(cd "$(dirname "$APK")" && shasum -c SHA256SUMS.txt)
adb -s "$SERIAL" install -r "$APK"
adb -s "$SERIAL" shell 'getprop ro.build.version.release; getprop ro.build.version.sdk; getprop ro.build.display.id; wm size'
adb -s "$SERIAL" shell am start -n "$PKG/com.unity3d.player.UnityPlayerGameActivity"
adb -s "$SERIAL" shell dumpsys input | rg 'Viewport INTERNAL:.*orientation='
adb -s "$SERIAL" exec-out screencap -p > honor318.png
```

Для повторения #168 в изолированном пакете QA, на новом ручном слоте, можно положить контрольный чекпойнт и открыть Continue. Проверка `test ! -e` останавливает команду при наличии сохранения. Для занятого ручного QA-слота сначала выделить отдельный логический профиль. Путь основной кампании в этих командах не используется.

```bash
QA_PKG='com.veilward.spiritdefense.honor159'
REMOTE="/sdcard/Android/data/$QA_PKG/files"
adb -s "$SERIAL" shell am force-stop "$QA_PKG"
adb -s "$SERIAL" shell "mkdir -p '$REMOTE' && test ! -e '$REMOTE/wave-checkpoint-v1.json' && test ! -e '$REMOTE/wave-checkpoint-v1.json.bak'" &&
  adb -s "$SERIAL" push Docs/review/ANDROID-PRERELEASE-318/replay/observatory-v3-w5-preparation.json "$REMOTE/wave-checkpoint-v1.json"
python3 Docs/review/HONOR-159/capture.py "$SERIAL" relaunch
```

## #159 · сопоставимый плотный бой до и после прогрева

Не менять частоту, яркость, положение планшета, чехол и условия зарядки между фазами. Начать после простоя и снять метаданные экрана, ОС и питания. Во время замера держать Veilward QA на переднем плане. Снимать видео после замера.

| Миссия | Повторяемый отрезок | Расстановка L1 | Печать |
| --- | --- | --- | --- |
| Святилище `eight-wave-ability-boss-v4` | W8, тики 331–510 | Flame (3,1), Tide (4,1), Steam (4,3), Stone (5,1) | тик 400 |
| Обсерватория `observatory-v3` | W6, тики 151–330 | Flame (−5,−1), Tide (−4,−3), Steam (−1,0), Flame (1,0) | тик 228 |

Стенд загружает одинаковую исходную расстановку перед каждым окном, выполняет каст на фиксированном тике и сравнивает боевые сигнатуры. Для каждой миссии он снимает по два окна на ×1 и ×2 до и после 20–30 минут повторов «Обсерватории» на ×2 в одном процессе. Исторический прогон #159 использовал `observatory-v2` и Android 14. Текущая проверка использует `observatory-v3` и Android 16.

Для повторной сборки нужны чистые Unity-входы от `f4057e0` и версия стенда из этого отчёта. Если используется готовый APK, держать рядом `apk.sha256` и `veilward-android-build.json`. [Реквизиты APK стенда](reports/honor-vc319-build.json) · [SHA файлов наложения](reports/honor-vc319-overlay.sha256.json)

```bash
QA=Docs/review/HONOR-159
BUILD=Builds/Android/HONOR-159/vc319-owner
python3 "$QA/build.py" "$BUILD" --version-code 319
APK_QA="$BUILD/veilward-0.1.0-vc319.apk"
(cd "$BUILD" && shasum -c apk.sha256)
OUT='Builds/Android/HONOR-159/physical-319'
caffeinate -dis python3 "$QA/capture.py" "$SERIAL" capture "$APK_QA" "$OUT" --seconds 1200
python3 "$QA/analyze.py" "$OUT" --out "$OUT/summary.json"
```

Для 25 минут передать `--seconds 1500`. Анализатор сверяет все 16 окон и сохраняет p95/p99 интервалов показа SurfaceFlinger, интервалы Unity, число кадров, RSS/PSS/Swap PSS, thermal status и температуру батареи. Приложить весь каталог сбора и отдельно отметить фризы, вылеты, слышимость звука и поведение Continue после горячего прогона. Для ручного повтора `python3 "$QA/capture.py" "$SERIAL" seed sanctuary` или `seed observatory` подготавливает ручной слот QA. С замеров возвращаются в профиль «Владелец» и оставляют основной пакет с исходным слотом.

[Стенд #142](https://github.com/AlexeyKravtsov95/Veilward/pull/142) · [Ручная проверка стенда](../HONOR-159/README.md) · [Исторический результат vc315](../HONOR-159/results.md) · [Задача #159](https://github.com/AlexeyKravtsov95/Veilward/issues/159)
