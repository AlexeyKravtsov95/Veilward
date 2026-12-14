#!/bin/bash
set -eu
D="${1:-$PWD/TestResults/MAP2}"
export VEILWARD_MIST_TERRACES_RESTART_ROOT="$D/history/5"
export VEILWARD_MOONLIT_RESTART_ROOT="$D/history/6"
export VEILWARD_STORM_RESTART_ROOT="$D/history/7"
for mode in write read; do
  if [ "$mode" = write ]; then
    filter='MistTerracesRestart_WriteWaveTwo;MoonlitRuinsMissionPlayModeTests.Restart_WritePreparationBeforeFinal;StormPassMissionPlayModeTests.Restart_WritePreparationBeforeFinal'
  else
    filter='MistTerracesRestart_ContinueReadsTheExactCheckpoint;MoonlitRuinsMissionPlayModeTests.Restart_ContinuesExactPreparationAndFinishes;StormPassMissionPlayModeTests.Restart_ContinuesExactPreparationAndFinishes'
  fi
  VEILWARD_MOUNTAIN_COLD=$mode "$D/run" "Cold-$mode" play -testFilter "HybridPanelTests.MountainColdSlots;$filter"
  python3 -B Scripts/verify_unity_test_results.py "$D/Cold-$mode.xml"
done
