# Пятая волна «Обсерватории» на Honor Pad X8a

База `bd0b5a3` (`main` после #165). [Спецификация и SWARM-02](../../OBSERVATORY_SWARM_AB.md)

## VERIFIED

### Замеры ×1 без Печати Разрыва

Все запуски начинаются перед волной 5 с 14 ОЗ Сердца, 111 свободного золота и пятью башнями L1 за 450 золота. На площадках `(-1,0)`, `(1,0)`, `(4,0)`, `(-1,2)`, `(3,2)` стоят соответственно пять башен Камня или Лисица, Лисица, Прилив, Прилив, Лисица. Таймеры башен сброшены, Печать готова и не используется. Пятая волна завершилась во всех шести проходах. Время измерено от запуска волны до ухода последнего врага с поля, включая утечки, при 30 тиках/с.

| Волна | Расстановка | Время | Потеря ОЗ | Обычные Тени | Духи Роя | Бронированные Тени |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| Исходная | Камень | 24,10 с · 723 | 2 | 2 | 0 | 0 |
| Исходная | Прилив + Лисица | 40,63 с · 1219 | 0 | 0 | 0 | 0 |
| Рой v1 · 28 ОЗ | Камень | 21,63 с · 649 | 0 | 0 | 0 | 0 |
| Рой v1 · 28 ОЗ | Прилив + Лисица | 27,53 с · 826 | 0 | 0 | 0 | 0 |
| Рой v2 · 44 ОЗ | Камень | 23,30 с · 699 | 8 | 0 | 8 | 0 |
| Рой v2 · 44 ОЗ | Прилив + Лисица | 28,33 с · 850 | 0 | 0 | 0 | 0 |

При 28 ОЗ духов обе расстановки сохраняют Сердце, а исходная волна с Камнем пропускает две обычные Тени. При 44 ОЗ Камень завершает бой быстрее Прилива с Лисицами и пропускает восемь духов. Прилив с Лисицами удерживает весь поток. Броня и расписание бронированных Теней совпадают, утечек бронированных Теней во всей матрице ноль. Вывод ограничен пятью заданными площадками и двумя расстановками.

Подбор проверил 40, 42, 44, 46, 48, 50, 52, 54, 56, 70, 84 и 96 ОЗ. При 40 ОЗ обе расстановки держали волну. На 42–46 ОЗ результат стабилен для обеих расстановок, поэтому для A/B выбраны 44 ОЗ. С 48 ОЗ массовая тактика стала заметно медленнее, на 84 и 96 ОЗ она также пропускала духов. В каждом пробном проходе менялось только поле ОЗ духа в копии конфига в памяти. Состав и цены совпадали с Play Mode. [Грубый поиск](reports/probe.xml.gz) · [Уточнение](reports/probe-fine.xml.gz) · [Матрица Play Mode](reports/matched.xml.gz)

### Кадры штатной камеры

Game View 1637×913, штатные свет, камера и масштаб. Горизонтальные сравнения сняты у ворот на тике 48 и в бою на тике 126. Духи отличаются от бронированных Теней размером и силуэтом, внутри группы перекрытия сохраняются. v2 использует те же спрайты, prefab и импорт #165, а увеличенные ОЗ дают больше живых духов на подходе.

| Расстановка | Исходная | Рой v1 | Рой v2 |
| --- | --- | --- | --- |
| Камень | [Ворота](frames/ab-original-single-gate.webp) · [Бой](frames/ab-original-single-fight.webp) | [Ворота](frames/ab-swarm-v1-single-gate.webp) · [Бой](frames/ab-swarm-v1-single-fight.webp) | [Ворота](frames/ab-swarm-v2-single-gate.webp) · [Бой](frames/ab-swarm-v2-single-fight.webp) |
| Прилив + Лисица | [Ворота](frames/ab-original-area-gate.webp) · [Бой](frames/ab-original-area-fight.webp) | [Ворота](frames/ab-swarm-v1-area-gate.webp) · [Бой](frames/ab-swarm-v1-area-fight.webp) | [Ворота](frames/ab-swarm-v2-area-gate.webp) · [Бой](frames/ab-swarm-v2-area-fight.webp) |

### Quality Gates и APK

- Static · 38/38 тестов скриптов, проверка версии Unity, пакетов, `.meta`, GUID и Assembly Definitions. [Отчёт](reports/Static.txt)
- EditMode · 1484/1484, включая REG214 и проверку версии v2. [XML](reports/EditMode.xml.gz)
- Графический PlayMode · 194/194, целевой SWARM-02 · 1/1. Во всех трёх Unity-отчётах ноль ошибок и пропусков. [Полный XML](reports/PlayMode.xml.gz) · [Целевой XML](reports/matched.xml.gz)
- Development APK `0.1.0 (316)` собрана из `6d75baf`. Размер 78 282 097 байт, ARM64/IL2CPP/OpenGLES3, minSdk 29, локальная debug-подпись. SHA-256 `bbb987e783ef8c5de452254770a3184efd08bcb4d4016f2d21496e76e3ca5664`. Подпись APK v2, ZIP и манифест прошли аудит. Отпечаток сертификата совпадает со сборками 314 и 315. [Квитанция сборки](reports/veilward-android-build.json) · [Аудит APK](reports/apk-audit.json) · [Сериализация Unity](reports/tracked-drift.json)

### APK на Android 15

На AVD Pixel Tablet (ARM64, 2560×1600) все шесть холодных запусков открыли свои пресеты и дали те же тики, ОЗ Сердца и число убийств, что и PlayMode. Чекпойнты перед стартом подтвердили 14 ОЗ, 111 свободного золота и пять башен за 450. Повторный запуск `swarm-v2-single` вернул исходную подготовку. «Продолжить» в обычном меню и меню #165 вернуло оба контрольных сохранения к волне 5. Обычный чекпойнт, оба маркера доступа, оценка Моста и чекпойнт Роя #165 побайтно совпали до и после проверки. [Результаты ADB](reports/android-smoke.json)

[Подготовка исходной волны](frames/android316/original-single-prep.webp) · [Рой v2 в бою](frames/android316/swarm-v2-area-combat.webp) · [Утечки Камня в v2](frames/android316/swarm-v2-single-complete.webp) · [Повторный холодный запуск](frames/android316/swarm-v2-single-relaunch.webp) · [Обычное меню](frames/android316/ordinary-menu.webp) · [Обычное продолжение](frames/android316/ordinary-continue.webp) · [Меню Роя #165](frames/android316/legacy-menu.webp) · [Продолжение Роя #165](frames/android316/legacy-continue.webp)

Эмулятор распаковывал ASTC и сообщил о неподдерживаемых вспомогательных шейдерах URP. Кадры и замеры подтверждают запуск боя, результат симуляции и экран подготовки в этой среде.

### Команды проверок

Unity 6000.3.28f1 на macOS arm64. EditMode и графический PlayMode запускались последовательно в одном checkout. Целевой PlayMode использовал ту же штатную сцену и вывел кадры отдельно.

```bash
editor=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
report="$PWD/TestResults/SwarmAB"
mkdir -p "$report"
"$editor" -batchmode -nographics -projectPath "$PWD" -buildTarget iOS \
  -runTests -testPlatform EditMode -testResults "$report/EditMode.xml" -logFile "$report/EditMode.log"
VEILWARD_OBSERVATORY_CAPTURE_DIR="$report/frames-final" caffeinate -dis "$editor" -projectPath "$PWD" -buildTarget iOS \
  -runTests -testPlatform PlayMode -testResults "$report/PlayMode.xml" -logFile "$report/PlayMode.log" \
  -screen-width 1600 -screen-height 900
VEILWARD_OBSERVATORY_CAPTURE_DIR="$report/frames" caffeinate -dis "$editor" -projectPath "$PWD" \
  -buildTarget iOS -runTests -testPlatform PlayMode \
  -testFilter SwarmAB_OpensMatchedPreparedBattlesAndMeasuresLeaksByEnemyType \
  -testResults "$report/matched.xml" -logFile "$report/matched.log" -screen-width 1600 -screen-height 900
for suite in EditMode PlayMode matched; do
  python3 Scripts/verify_unity_test_results.py "$report/$suite.xml"
done
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
git diff --check origin/main
```

При достаточном свободном месте APK из чистого коммита собирается штатной командой.

```bash
python3 Scripts/export-android.py --version 0.1.0 --version-code 316 --development
```

После первого `ENOSPC` тот же экспортёр повторён из того же коммита с каталогом staging и сгенерированным Gradle-проектом на временных RAM-дисках. В обычный каталог артефактов перенесены APK и отчёты, затем SHA-256 проверен повторно. Служебная сериализация Unity восстановлена из коммита, изменения карт, материалов, пакетов и настроек проекта в PR отсутствуют.

## Ручной прогон на Honor Pad X8a

Из корня проекта установите development APK через ADB на подключённый планшет. `adb install -r` сохраняет данные установки с той же подписью.

```bash
adb devices -l
adb install -r Builds/Android/0.1.0-316/veilward-0.1.0-vc316.apk
app=com.veilward.spiritdefense
activity="$(adb shell cmd package resolve-activity --brief "$app" | tail -n 1 | tr -d '\r')"
run_wave() {
  adb shell am force-stop "$app"
  adb shell am start -n "$activity" --es veilward_swarm_ab "$1"
}
```

Запускайте команды по одной. После каждой команды игра открывает подготовку к пятой волне. Проверьте 14 ОЗ, 111 золота и ×1. Нажмите «Начать волну», оставьте башни на местах и дождитесь завершения без Печати. Запишите итоговые ОЗ и вид врагов, дошедших до Сердца. Для повторного прогона выполните ту же команду холодного запуска.

```bash
# Сравнение исходной волны с #165
run_wave original-single
run_wave swarm-v1-single
run_wave original-area
run_wave swarm-v1-area

# Два дополнительных прохода с 44 ОЗ духов. Сравнить с исходными проходами выше
run_wave swarm-v2-single
run_wave swarm-v2-area
```

Чекпойнты шести пар лежат в `observatory-swarm-ab/<пара>` внутри каталога сохранений приложения. Каждый холодный запуск загружает одинаковую подготовку. Холодный запуск без extra возвращает обычную кампанию, а `--ez veilward_swarm true` открывает профиль #165 с 28 ОЗ духов.

```bash
adb shell am force-stop "$app"
adb shell am start -n "$activity"
```

## NOT VERIFIED / BLOCKED

Физический ручной прогон Honor Pad X8a ожидается. Решение о включении в кампанию принимает владелец после плейтеста.
