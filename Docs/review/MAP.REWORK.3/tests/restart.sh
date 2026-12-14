#!/bin/bash
set -eu
D="${1:-$PWD/TestResults/MAP3}"
export VEILWARD_ARCHIVE_RESTART_ROOT="$D/history/8"
export VEILWARD_CRIMSON_GATE_RESTART_ROOT="$D/history/9"
export VEILWARD_LAST_SEAL_RESTART_ROOT="$D/history/10"
export VEILWARD_FINAL_EVENTS="$D/events"
for mode in write read; do
  method=Restart_WritePreparationBeforeFinal
  if [ "$mode" = read ]; then method=Restart_ContinuesExactPreparationAndFinishes; fi
  filter="SunkenArchiveMissionPlayModeTests.$method;CrimsonGateMissionPlayModeTests.$method;LastSealMissionPlayModeTests.$method"
  VEILWARD_FINAL_COLD=$mode "$D/run" "Cold-$mode" play -testFilter "HybridPanelTests.FinalColdSlotsAndResults;$filter"
  python3 -B Scripts/verify_unity_test_results.py "$D/Cold-$mode.xml"
done
"$D/run" Cold-record play -testFilter 'LastSealMissionPlayModeTests.Restart_CompletedRecordWithoutCombatSlot'
python3 -B Scripts/verify_unity_test_results.py "$D/Cold-record.xml"
