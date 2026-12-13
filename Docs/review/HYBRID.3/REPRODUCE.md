# Как повторить HYBRID.3

Из корня проекта в одном checkout, при закрытом Editor. Вывод идёт в TestResults. Для отснятых кадров и холодных слотов при повторе использовать пустые каталоги. `tests/run` задаёт Unity 6000.3.28f1, iOS как активную платформу, отключённую компиляцию Burst и графический PlayMode. Флаг `-nographics` только у EditMode. На машине проверки установлены macOS 27.0.1 arm64, Python 3.12.13 и FFmpeg. Внешние SDK, подпись, пакеты и сборка Player не нужны.

## Исходный выпуск

На 3c442b80 поверх #195 были добавлены измерения и отдельный путь вывода. Код правил ещё не менялся. Перед переходом между коммитами проверять состояние проекта и активные процессы. Не переключать работающий Editor. Для проверки опубликованных данных достаточно скрипта в последнем разделе.

```bash
D="$PWD/TestResults/HYBRID.3"
mkdir -p "$D/before" "$D/control"
cp Docs/review/HYBRID.2/tests/run "$D/run"
chmod +x "$D/run"
"$D/run" Control edit -testFilter 'HybridBalanceTests.IsolatedNeighborMoves;HybridBalanceTests.NewCampaignSmoke;HybridBalanceTests.ExpandedRecipesOnEveryMap'
VEILWARD_HYBRID="$D/before" VEILWARD_H3="$D/before" "$D/run" Pre play -testFilter 'HybridPanelTests.ArmorSignals;HybridPanelTests.ReactionClock;HybridPanelTests.MistFlyerAtImpact;HybridPanelTests.FourAttacksAtBothSpeeds'
```

## Реализация и полные проверки

Domain, Rules, Compare и Holdout — промежуточные целевые прогоны, численность на поздних коммитах меняется. На итоговой версии полные наборы включают их сценарии. Не суммировать повторные запуски. Прогоны Unity выполнять по одному. В ходе полного EditMode тесты пересоздают сцены и могут изменить сериализацию Unity. Проверять diff между запусками, исключить только возникшие при этом изменения YAML. Исходные сцены, материалы и префабы в PR сохранены.

```bash
D="$PWD/TestResults/HYBRID.3"
R=Docs/review/HYBRID.3
mkdir -p "$D/after" "$D/ui" "$D/cold"
cp "$R/tests/run" "$D/run"
chmod +x "$D/run"
"$D/run" Domain edit -testFilter 'HybridEvolutionTests;HybridBalanceTests;ExpandedHybridTests;WaveCheckpointStoreTests'
"$D/run" Rules edit -testFilter 'HybridBalanceTests.Blessing;HybridEvolutionTests'
VEILWARD_HYBRID="$D/after" VEILWARD_H3="$D/after" "$D/run" Signals play -testFilter 'HybridPanelTests.ArmorSignals;HybridPanelTests.ReactionClock;HybridPanelTests.MistFlyerAtImpact;HybridPanelTests.FourAttacksAtBothSpeeds'
VEILWARD_HYBRID="$D/ui" VEILWARD_H3="$D/ui" "$D/run" Choice play -testFilter 'HybridPanelTests.Blessing;HybridPanelTests.ArmorSignals;HybridPanelTests.AllHybrid2MissionsFromMenu;HybridPanelTests.RealCampaignVictoriesRetryAndNext'
ffmpeg -v error -framerate 10 -i "$D/ui/frames/%04d.jpg" -an -c:v libx264 -threads 2 -crf 17 -pix_fmt yuv420p -movflags +faststart "$R/choice.mp4"
"$D/run" Compare edit -testFilter 'HybridBalanceTests.BlessingAttribution;HybridBalanceTests.IsolatedNeighborMoves'
"$D/run" Holdout edit -testFilter 'HybridBalanceTests.BlessingHoldout'
VEILWARD_H3_COLD=write "$D/run" ColdWrite play -testFilter 'HybridPanelTests.BlessingColdSlots'
(cd "$D/cold" && shasum -a 256 */wave-checkpoint*) > "$D/write.sha256"
VEILWARD_H3_COLD=read "$D/run" ColdRead play -testFilter 'HybridPanelTests.BlessingColdSlots'
(cd "$D/cold" && shasum -a 256 */wave-checkpoint*) > "$D/read.sha256"
cmp "$D/write.sha256" "$D/read.sha256"
"$D/run" Focus play -testFilter 'HybridPanelTests.BlessingFoxAndAffordableFinalPurchase;HybridPanelTests.BlessingRangeMatches;HybridPanelTests.ReactionOverflow'
"$D/run" Regress play -testFilter 'AbilityPlayModeTests;BossPlayModeTests.Balance1_NewGame;HybridPanelTests.ArchivedHybrid2;PreviewAndBuiltGaleL1;PreviewAndBuiltStoneL1;PreviewAndBuiltTideL1'
# После замечания P3
"$D/run" Idle play -testFilter 'HybridPanelTests.BlessingFoxAndAffordableFinalPurchase'
"$D/run" EditMode edit
"$D/run" PlayMode play
for file in "$R/data/"*.csv; do cmp "$file" "$D/replay/${file##*/}" || exit 1; done
./Scripts/run-static-checks.sh
python3 -B Scripts/tests/test_ios_export.py
python3 -B Scripts/tests/test_android_export.py
python3 -B ArtSource/InkAndLanterns/prepare_sprites.py --family hybrids --check
python3 -B ArtSource/InkAndLanterns/prepare_sprites.py --family hybrids --check-hashes
git diff --check
git diff --check origin/main...HEAD
```

## Проверка приложенных файлов без запуска Unity

XML упакованы gzip. В опубликованных XML домашний каталог заменён на ~. Верификатор запускался и на оригиналах. Проверка таблиц дополнительно сверяет исходные журналы и новые снимки. В `cold/backup` намеренно повреждён основной JSON для проверки чтения резервной копии.

```bash
set -e
R=Docs/review/HYBRID.3
D="$PWD/TestResults/HYBRID.3"
mkdir -p "$D"
(cd "$R/tests" && shasum -a 256 -c xml.sha256)
for file in "$R/tests/"*.xml.gz; do
    gzip -dc "$file" > "$D/verify.xml"
    python3 Scripts/verify_unity_test_results.py "$D/verify.xml"
done
(cd "$R/tests/cold" && shasum -a 256 -c ../read.sha256)
python3 -B "$R/tests/report.py" > "$D/TABLES.md"
cmp "$D/TABLES.md" "$R/TABLES.md"
```
