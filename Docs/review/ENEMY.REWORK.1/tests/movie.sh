#!/bin/bash
# Исходные JPG из Game View, без интерполяции между тиками.
set -eu
d="$PWD/TestResults/ENEMY.REWORK.1"
out="$PWD/Docs/review/ENEMY.REWORK.1"
mkdir -p "$out/tests"
for speed in 1 2; do
    film="$d/After/20x9/film/$speed"
    movie="$out/battle-x$speed.mp4"
    ffmpeg -nostdin -loglevel error -y \
        -framerate 30 -pattern_type glob -i "$film/shade/*.jpg" \
        -framerate 30 -pattern_type glob -i "$film/armored-shade/*.jpg" \
        -framerate 30 -pattern_type glob -i "$film/flyer/*.jpg" \
        -framerate 30 -pattern_type glob -i "$film/swarm/*.jpg" \
        -framerate 30 -pattern_type glob -i "$film/rift-warden/*.jpg" \
        -filter_complex "[0:v][1:v][2:v][3:v][4:v]concat=n=5:v=1:a=0[v]" -map '[v]' \
        -pix_fmt yuv420p -c:v libx264 -preset fast -crf 15 -movflags +faststart "$movie"
    ffprobe -v error -show_entries stream=codec_name,width,height,avg_frame_rate,duration,nb_frames \
        -of default=noprint_wrappers=1 "$movie" | tee "$out/tests/video-$speed.txt"
    ffmpeg -nostdin -loglevel error -xerror -i "$movie" -f null -
done
