# #159 · Проверки сборки и профиля

## VERIFIED

| Проверка | Результат |
| --- | --- |
| Source SHA | `f7c1fd67a4196e00f2c7fe0a86c9e164840544c5`, merge #161 в `main` |
| APK | `0.1.0`, versionCode `315`, `com.veilward.spiritdefense.honor159` |
| SHA-256 APK | `a69f11db1d5aded1d4494c416e652a6a08e89d1fd6643e8320cc246928834d66` |
| Unity | `6000.3.28f1`, Release IL2CPP ARM64, локальная v2 debug-подпись |
| APK manifest | min API 29, target API 36, OpenGL ES 3, `userLandscape` (11) |
| Static | 38/38 и проверки Unity версии, packages, `.meta`, GUID, asmdef |
| Python harness | 5/5 |
| EditMode | 1464/1464 |
| PlayMode | 189/189, графический Editor с Android target |

Во всех тестовых наборах 0 failed, skipped и inconclusive. Build log содержит одно предупреждение Unity о Diagnostic Data и debug symbols. `aapt2` подтвердил отдельный package ID, `apksigner` подтвердил подпись, SHA трёх файлов временного overlay воспроизводятся из источника. Android показал оба пакета одновременно. Автоматический прогон хранит данные в `honor159-auto-save`, ручной Continue читает корень данных QA-приложения.

На Honor через штатный Continue открылись подготовка к W8 «Святилища» с 20 HP и W6 «Обсерватории» с 14 HP. В каждом профиле 185 золота и четыре башни. После запуска боя, `force-stop` и открытия без `seed` оба чекпоинта совпали побайтно с исходной подготовкой. Повторный Continue открыл тот же уровень. В короткой проверке «Святилища» Home → возврат показал Paused и кнопку Resume поверх боя.

Короткая автоматическая серия дала 8 окон и 5 199 timestamp’ов SurfaceFlinger. В каждом окне одного уровня совпали боевые сигнатуры. Первую длительную попытку прервал сброс общего ADB-сервера при выходе Unity Editor примерно через 2,5 минуты нагрузки. В следующей попытке Honor завершил 25:04 нагрузки и записал все 16 игровых окон. macOS ушла в Idle Sleep с 21:32:33 до 21:42:28 по Новосибирску. В логе SurfaceFlinger отсутствуют горячие окна. После разблокировки Honor повтор с `caffeinate -dis` собрал полную холодную и горячую серии и 20:00,27 нагрузки на ×2. [Итоговые измерения](results.md).

## Команды

```sh
python3 Docs/review/HONOR-159/build.py Builds/Android/HONOR-159/vc315
./Scripts/run-static-checks.sh
PYTHONDONTWRITEBYTECODE=1 python3 Docs/review/HONOR-159/test_harness.py -v
./Scripts/run-edit-mode-tests.sh batch
out="$PWD/Builds/Android/HONOR-159/gates"
APK="$PWD/Builds/Android/HONOR-159/vc315/veilward-0.1.0-vc315.apk"
android='/Applications/Unity/Hub/Editor/6000.3.28f1/PlaybackEngines/AndroidPlayer'
editor='/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity'
"$editor" -projectPath "$PWD" -buildTarget Android -runTests \
  -testPlatform PlayMode -testResults "$out/PlayMode.xml" -logFile "$out/PlayMode.log"
python3 Scripts/verify_unity_test_results.py "$out"
"$android/SDK/build-tools/36.0.0/apksigner" verify --verbose "$APK"
"$android/SDK/build-tools/36.0.0/aapt2" dump xmltree "$APK" --file AndroidManifest.xml
git diff --check
```

Сборка и тесты выполнялись в исходном checkout. Сохранены журналы и XML тестов. Генерация сцен в тестах и импорт Unity записали временные изменения, которые сняты по сравнению с состоянием до собственных запусков.
