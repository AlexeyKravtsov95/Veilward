#!/bin/bash
set -eu
D="${1:-$PWD/TestResults/MAP1}"
mkdir -p "$D"
for pass in 1 2; do
 "$D/run" S$pass build Veilward.Editor.BattleEnvironmentBuilder.RebuildSanctuaryLandscape
 "$D/run" B$pass build Veilward.Editor.BattleSceneBuilder.RebuildBridgeMission
 "$D/run" W$pass build Veilward.Editor.BattleSceneBuilder.RebuildWindGardenMission
 LC_ALL=C shasum -a 256 Assets/_Game/{Scenes/Battle.unity*,Prefabs/Battlefield/P_Environment_{BridgeBetweenIslands,WindGarden}.prefab*,Art/{Textures/Battlefield/{*DayLand.png*,*DaySky.png*,BridgeSpan.png*},Materials/Battlefield/MAT_{Garden_*,Sanctuary_*,Bridge_{Sky,AltarLand,Land,Timber}.mat*},Models/Battlefield/{BridgeRoute,WindGardenRoute,SanctuaryRoute,SanctuaryMeadow}.asset*}} > "$D/round-$pass.sha256"
done
diff -u "$D/round-1.sha256" "$D/round-2.sha256"
"$D/run" Validate build Veilward.Editor.IosBuild.ValidateProject
