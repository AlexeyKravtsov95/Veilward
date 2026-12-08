# Rift Seal (#158)

База сравнения — `188f77ac1e53f9ee6bbc2a0031ba3b6fd9508426`. [Тикет #158](https://github.com/AlexeyKravtsov95/Veilward/issues/158) · [Регрессии SEAL158](../../REGRESSION.md#ритуальная-печать-rift-seal-158).

## VERIFIED

| Состояние | До | После |
| --- | --- | --- |
| Допустимое наведение | [Кадр 55](aim-before.png) | [Кадр 55](aim-after.png) |
| Расходящаяся вспышка | [Кадр 72](cast-before.png) | [Кадр 72](cast-after.png) |
| Допустимость и урон | | [Нет целей, кадр 18](invalid-after.png) · [Акцент попадания, кадр 76](hit-after.png) |

Кадры 1600×1000 сняты в Unity 6000.3.28f1 на macOS 27.0.1 arm64, с игровой камерой и освещением сцены Battle. Запись показывает управляемую волну из 15 Теней и шесть типов башен. Для каждого множителя сопоставлены одинаковые тики и координаты до и после. На кадрах видны центр, читаемая часть контура по границе действия, дорога, силуэты Теней и зелёные полосы HP. Сегменты контура за моделями закрываются моделями. Маленькая центральная метка с тёмной обводкой остаётся поверх боевых VFX. Недопустимая точка обозначена красным крестом и отключённым подтверждением.

[Запись Play Mode со звуком](battle-1x-2x.mp4) длится 4,27 с. Каждый отрезок включает наведение без цели, отмену, наведение на группу, подтверждение и попадание. Звук записан из мастер-шины Unity вместе с музыкой, атаками и реакциями при Master/Music/SFX 100%. Видеоряд из Game View, 60 кадров/с, звук stereo 48 кГц.

| Скорость | Подтверждение и первый контур | Искры и запуск звука попадания | Попадания / суммарная потеря HP | Пик Unity PCM |
| --- | ---: | ---: | ---: | ---: |
| ×1 | 1,133 с | 1,267 с | 15 / 1727 | −3,33 dBFS |
| ×2 | 3,267 с | 3,400 с | 15 / 1729 | −3,62 dBFS |

В обоих отрезках новая вспышка стартует на кадре 68, а искры и голос попадания появляются вместе на кадре 76. Сопоставление формы волны `SealHit` с записанным стереомиксом даёт акцент около кадра 77 на обеих скоростях. Разница укладывается в один кадр. На каждом отрезке после изменения записано 102 400 сэмплов на канал, 0 сэмплов с клиппингом. Полный H.264/AAC декодируется, true peak AAC −3,6 dBTP.

`BattleSimulation` отклоняет точку без живых целей с `NoTargets`. В UI подтверждение недоступно, а попытка через команду оставляет cooldown и номер каста прежними без VFX/SFX. На границе Presentation отдельно проверено принятое событие без положительного события урона. Оно даёт только контур и звук каста. Оба реальных попадания дают те же потери HP до и после правки. Домен, баланс и форматы сохранений совпадают с базой.

### Источники и импорт

Геометрию строят `AbilityPreviewView` и `AbilityEffectView` на XZ-плоскости с радиусом из preview/события каста. У метки есть явная ссылка на существующий overlay-материал в Battle и в сборщике сцены. Волна расширяется 280 мс. Искра и голос попадания запускаются через 125 мс после каста по общей шкале активных кадров при ×1 и ×2. Пауза замораживает ещё не воспроизведённую пару. После Resume она доигрывает оставшееся время. При длинном кадре первая видимая искра появляется вместе со звуком. UI и здоровье обновляются на штатном тике.

Два WAV — оригинальный синтез VEILWARD. У каста низкий удар длительностью 103 мс, у попадания более высокий короткий акцент длительностью 100 мс. Пик каста на 40–60 мс ниже первых 20 мс на 12,9 dB. Оба мастер-файла пересобираются побайтно. Остальные WAV синтеза, GUID, настройки импорта и ссылки каталога совпадают. Unity использует mono ADPCM 32 кГц, Decompress On Load, preloaded, с отключённой нормализацией. [Исходник, provenance и команда пересборки](../../../ArtSource/Audio/Gameplay/README.md).

### Команды захвата и кодирования

На базовой и проверяемой ревизиях в единственном Editor проекта, с тем же драйвером вне `Assets`, запустить команды ниже. Параметр `reviewed` заменить на `before` для исходной ревизии. После появления `complete.txt` остановить Play Mode. Драйвер задаёт тестовую волну и временные настройки мастера в памяти. Сцена и игровые ассеты берутся из checkout.

```sh
unity command editor.playmode set_run_in_background --enabled true
unity command editor.playmode start
unity status --until-ready
unity command script run --file Docs/review/RIFT-SEAL-158/RecordRiftSeal.cs \
  --entry RecordRiftSeal.Begin --args '["reviewed"]'
unity command editor.playmode stop
out=TestResults/Issue158/reviewed
proof=Docs/review/RIFT-SEAL-158
ffmpeg -nostdin -v error \
  -framerate 60 -i "$out/1x/%03d.png" -f f32le -ar 48000 -ac 2 -i "$out/1x/master.f32" \
  -framerate 60 -i "$out/2x/%03d.png" -f f32le -ar 48000 -ac 2 -i "$out/2x/master.f32" \
  -filter_complex '[0:v][1:a][2:v][3:a]concat=n=2:v=1:a=1' \
  -c:v libx264 -preset fast -crf 20 -pix_fmt yuv420p -c:a aac -b:a 192k -movflags +faststart \
  "$proof/battle-1x-2x.mp4"
ffmpeg -nostdin -v error -xerror -i "$proof/battle-1x-2x.mp4" -f null -
ffmpeg -nostdin -i "$proof/battle-1x-2x.mp4" -af ebur128=peak=true -f null -
```

### Тесты

| Набор | Прошло |
| --- | ---: |
| Static и проверки проекта | 38/38 |
| Полный EditMode | 1464/1464 |
| — `AbilityPresentationTests` | 22/22 |
| — `BattleAbilityTests` и `BattleAbilityDefinitionTests` | 71/71 |
| — `BattleSoundEventsTests` | 8/8 |
| Полный PlayMode, после ревью | 189/189 |
| — `AbilityPlayModeTests` и `AbilityBossIntegrationPlayModeTests` | 11/11 |
| — `MusicIntegrationPlayModeTests` | 17/17 |
| — `BasicProjectilePlayModeTests` | 2/2 |

В итоговых прогонах 0 failed, skipped и inconclusive. Первый полный PlayMode дал 186/187. Тест финального каста отсчитал пропускаемый кадр после `ResetPresentation` и проверил hit-голос раньше срока. В тесте явно обработан этот кадр. Повтор на итоговой сцене дал 186/187 по сценарию `Vfx1B05_RealUpdateMovesEveryFamilyAndFreezesShotAndRenderedStatusGeometry`. За 25 секунд он увидел два из трёх ожидаемых состояний. Сценарий прошёл в следующем полном прогоне 187/187 и после ревью. Два замечания ревью закрыты отдельными проверками паузы и длинного кадра при ×1 и ×2. Пересериализацию, выполненную Unity при импортировании и проверке сборщика сцен, восстановили в рабочем checkout. Сериализованная ссылка на материал подтверждена после сборки сцены и в итоговой сохранённой Battle.

```sh
out="$PWD/TestResults/Issue158"
editor=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
"$editor" -projectPath "$PWD" -buildTarget Android -runTests \
  -testPlatform PlayMode -testResults "$out/PlayMode-reviewed.xml" -logFile "$out/PlayMode-reviewed.log"
"$editor" -batchmode -nographics -projectPath "$PWD" -buildTarget Android -runTests \
  -testPlatform EditMode -testResults "$out/EditMode-reviewed.xml" -logFile "$out/EditMode-reviewed.log"
for report in PlayMode-reviewed EditMode-reviewed; do
  python3 Scripts/verify_unity_test_results.py "$out/$report.xml"
done
python3 ArtSource/Audio/Gameplay/render_sfx.py --out "$out/repro"
cmp "$out/repro/SealCast.wav" Assets/_Game/Audio/Sfx/SealCast.wav
cmp "$out/repro/SealHit.wav" Assets/_Game/Audio/Sfx/SealHit.wav
git diff --check origin/main HEAD
```

## NOT VERIFIED / BLOCKED

Физический Honor Pad и оценка звучания на динамиках устройства относятся к общей device-приёмке #53/#54/#55. Планшетный Game View подтверждает читаемость в редакторском профиле 16:10.
