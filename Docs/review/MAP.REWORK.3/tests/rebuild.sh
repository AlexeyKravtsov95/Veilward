#!/bin/bash
set -eu
D="${1:-$PWD/TestResults/MAP3}"
for pass in 1 2; do
  for location in SunkenArchive CrimsonGate LastSeal; do
    "$D/run" "$location$pass" build "Veilward.Editor.BattleSceneBuilder.Rebuild${location}Mission"
  done
  "$D/run" "Validate$pass" build Veilward.Editor.IosBuild.ValidateProject
  LC_ALL=C shasum -a 256 Assets/_Game/{Scenes/Battle.unity*,Prefabs/Battlefield/P_Environment_{SunkenArchive,CrimsonGate,LastSeal}.prefab*,Art/{Textures/Battlefield/{Archive,Crimson,Seal}{Sky,Land}.png*,Sprites/Battlefield/{ArchiveKeeper,CrimsonBastion,SealAltar}.png*,Materials/Battlefield/MAT_{{Archive,Crimson,Seal}_{Sky,Land},{SunkenArchive,CrimsonGate,LastSeal}_Flagstone}.mat*,Models/Battlefield/{SunkenArchive,CrimsonGate,LastSeal}Route.asset*}} > "$D/round-$pass.sha256"
done
diff -u "$D/round-1.sha256" "$D/round-2.sha256"
