#!/bin/bash
set -euo pipefail
device="$(adb -d get-serialno)"
peak="$(adb -s "$device" shell settings get system peak_refresh_rate)"
minimum="$(adb -s "$device" shell settings get system min_refresh_rate)"
restore_setting() {
  if [ "$2" = null ]; then
    adb -s "$device" shell settings delete system "$1"
  else
    adb -s "$device" shell settings put system "$1" "$2"
  fi
}
restore() {
  restore_setting peak_refresh_rate "$peak"
  restore_setting min_refresh_rate "$minimum"
  adb -s "$device" shell settings get system peak_refresh_rate
  adb -s "$device" shell settings get system min_refresh_rate
}
trap restore EXIT
adb -s "$device" shell settings put system min_refresh_rate 60.0
adb -s "$device" shell settings put system peak_refresh_rate 60.0
"$@"
