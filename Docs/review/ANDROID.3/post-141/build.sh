#!/bin/bash
set -euo pipefail

probe="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
root="$(git rev-parse --show-toplevel)"
cd "$root"
out="${VEILWARD_AND3_OUT:-$root/Builds/Android/ANDROID.3-post-141}/$1"
mkdir -p "$out"

python3 "$probe/instrument.py" apply
trap 'python3 "$probe/instrument.py" restore' EXIT
shasum -a 256 Assets/_Game/Scripts/Presentation/AndroidBattleProbe.cs > "$out/probe.sha256"

# Версия пакета общая для обеих ревизий, чтобы устанавливать их в любом порядке.
VEILWARD_ANDROID_VERSION=0.1.0 \
VEILWARD_ANDROID_VERSION_CODE=308 \
VEILWARD_ANDROID_DEVELOPMENT=0 \
VEILWARD_ANDROID_OUTPUT="$out" \
VEILWARD_SOURCE_SHA="$(git rev-parse HEAD)" \
  unity run . --timeout 1200 --log-file "$out/Unity.log" --no-tail -- \
    -nographics -buildTarget Android -executeMethod Veilward.Editor.AndroidBuild.Export
(cd "$out" && shasum -a 256 veilward-0.1.0-vc308.apk > apk.sha256)
