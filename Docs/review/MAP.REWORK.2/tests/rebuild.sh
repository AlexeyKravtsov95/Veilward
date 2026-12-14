#!/bin/bash
set -eu
D="${1:-$PWD/TestResults/MAP2}"
for pass in 1 2; do
  for location in MistTerraces MoonlitRuins StormPass; do
    "$D/run" "$location$pass" build "Veilward.Editor.BattleSceneBuilder.Rebuild${location}Mission"
  done
  "$D/run" "Validate$pass" build Veilward.Editor.IosBuild.ValidateProject
  LC_ALL=C shasum -a 256 Assets/_Game/{Scenes/Battle.unity*,Prefabs/Battlefield/P_Environment_{MistTerraces,MoonlitRuins,StormPass}.prefab*,Art/{Textures/Battlefield/{Terraces,Ruins,Pass}{Sky,Land}.png*,Sprites/Battlefield/{TerracesPavilion,RuinsApse,PassBastion}.png*,Materials/Battlefield/MAT_{Terraces_*,Ruins_*,Pass_*,MoonlitRuins_Flagstone.mat*,StormPass_Flagstone.mat*},Models/Battlefield/{MistTerraces,MoonlitRuins,StormPass}Route.asset*}} > "$D/round-$pass.sha256"
done
diff -u "$D/round-1.sha256" "$D/round-2.sha256"
