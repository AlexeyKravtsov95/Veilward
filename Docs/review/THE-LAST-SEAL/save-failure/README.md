# LS-05 · Отказ записи финальной победы

Оба сценария доходят до настоящей победы в «Последней печати» в Play Mode. Отказ воспроизводится в отдельном временном профиле каталогом на пути файла рекорда `campaign-stars-v1-last-seal-v1`. Боевой слот доступен.

## VERIFIED

| Сценарий | Результат |
| --- | --- |
| Временный отказ | Пока путь рекорда занят, результат показывает «Победа ещё не сохранена». После освобождения пути «Повторить запись» сохраняет три звезды и Victory, а экран показывает «Кампания пройдена» и 30/30. Повторный тап до обновления подписей оставляет результат открытым. |
| Постоянный отказ | Подписи соответствуют действиям после ухода в фон, смены языка во время паузы и возврата. Повтор записи оставляет предупреждение. «На карту без записи» открывает страницу 2 с выбранным узлом 10 и счётом 27/30. Содержимое основного и резервного слотов совпадает побайтно до и после выхода и Continue. Continue восстанавливает полный DTO подготовки шестой волны. |

В состоянии ошибки обе кнопки доступны. Вторая кнопка выполняет переход без вызова записи рекорда. После успешной записи кнопки снова открывают карту и запускают повтор финала.

| Кадры штатного Play Mode | EN | RU |
| --- | --- | --- |
| 20:9 · 1600×720 | [кадр](frames/20x9-en-save-failed.webp) | [кадр](frames/20x9-ru-save-failed.webp) |
| 16:10 · 1600×1000 | [кадр](frames/16x10-en-save-failed.webp) | [кадр](frames/16x10-ru-save-failed.webp) |

Целевой PlayMode **2/2**, полный PlayMode **251/251**, EditMode **1501/1501**. В XML ноль падений, пропусков и неопределённых результатов. Static **38/38**, `IosBuild.ValidateProject` и `git diff --check origin/main` прошли. Контрольные суммы окружения и сцен совпали с предыдущими **30/30**. [Целевой PlayMode](reports/Focused.xml.gz) · [PlayMode](reports/PlayMode.xml.gz) · [EditMode](reports/EditMode.xml.gz) · [Static](reports/Static.txt)

### Воспроизведение

Unity 6000.3.28f1, iOS в Editor, Game View на Metal, macOS 27.0.1 (26A434), arm64.

```bash
results="$PWD/TestResults/LastSealSaveFailure"
mkdir -p "$results"

awk '{print $2}' Docs/review/THE-LAST-SEAL/rebuild.sha256 | tar -cf "$results/generated-assets.tar" -T -

run_play() {
  local name="$1" capture="$2"
  shift 2
  caffeinate -disu open -W -a "/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app" \
    --env "VEILWARD_LAST_SEAL_CAPTURE_DIR=$capture" \
    --args -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation -runTests -testPlatform PlayMode \
    -testResults "$results/$name.xml" -logFile "$results/$name.log" -screen-width 1600 -screen-height 900 "$@"
  python3 Scripts/verify_unity_test_results.py "$results/$name.xml"
}

run_play Focused "$results/frames" -testFilter 'LastSealMissionPlayModeTests.*RecordFailure'
unity run . --log-file "$results/Validate.log" --no-tail -- \
  -nographics -buildTarget iOS -executeMethod Veilward.Editor.IosBuild.ValidateProject
tar -xf "$results/generated-assets.tar"

unity test . --mode EditMode --output "$results/EditMode.xml" -- \
  -nographics -buildTarget iOS -logFile "$results/EditMode.log"
python3 Scripts/verify_unity_test_results.py "$results/EditMode.xml"
tar -xf "$results/generated-assets.tar"
run_play PlayMode ""
tar -xf "$results/generated-assets.tar"
shasum -c Docs/review/THE-LAST-SEAL/rebuild.sha256

PYTHONDONTWRITEBYTECODE=1 ./Scripts/run-static-checks.sh
git diff --check origin/main
```

После прогонов восстановлены контрольные байты сгенерированных файлов и служебные изменения существующих Unity-ассетов.

## NOT VERIFIED / BLOCKED

Физический iPhone остаётся в предрелизной приёмке #53/#54/#55.
