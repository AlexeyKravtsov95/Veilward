#!/bin/bash
# Исходные кадры Game View ×1. Каждый тик показан один раз, с замедлением вчетверо.
set -eu
film="$PWD/TestResults/ENEMY.REWORK.1/After/20x9/film/1/armored-shade"
out="${1:-$PWD/Docs/review/ENEMY.REWORK.1}"
ffmpeg -nostdin -loglevel error -y -framerate 15/2 -start_number 190 -i "$film/%04d.jpg" \
    -frames:v 36 -vf 'crop=240:156:708:324,scale=960:624:flags=neighbor' \
    -pix_fmt yuv420p -c:v libx264 -preset fast -crf 13 -movflags +faststart "$out/armored-step.mp4"
