#!/bin/bash
set -eu
d="$PWD/TestResults/ENEMY.REWORK.1"
mkdir -p "$d"
u=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
rebuild_enemies() {
    caffeinate -dis "$u" -batchmode -nographics -quit -projectPath "$PWD" -buildTarget iOS \
        --burst-disable-compilation -logFile "$d/$2.log" \
        -executeMethod Veilward.Editor.InkBattleArtBuilder.$1
}
for pass in 1 2; do
  for method in RebuildGroundEnemies ImportAndBindSwarm ImportAndBindFlyer; do
    rebuild_enemies "$method" "$method-$pass"
  done
  shasum -a 256 Assets/_Game/Art/Sprites/InkAndLanterns/*Stride*.png{,.meta} Assets/_Game/Prefabs/InkAndLanterns/{ArmoredShade,Shade,Flyer,Swarm,Warden}.prefab{,.meta} Assets/_Game/Scenes/Battle.unity > "$d/import-$pass.sha256"
done
diff -u "$d/import-1.sha256" "$d/import-2.sha256"
