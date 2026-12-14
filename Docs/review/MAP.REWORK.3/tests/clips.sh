#!/bin/bash
set -eu
D="${1:-$PWD/TestResults/MAP3}"
R="${2:-Docs/review/MAP.REWORK.3}"
for n in 8 9 10; do
    ffmpeg -y -v error -framerate 10 -start_number 1 -i "$D/clips/$n/%03d.jpg" -an -c:v libx264 -threads 2 -crf 17 -pix_fmt yuv420p -movflags +faststart "$R/$n.mp4"
    ffprobe -v error -show_entries stream=codec_name,width,height,nb_frames,duration,r_frame_rate -of csv "$R/$n.mp4"
    test "$(ffprobe -v error -show_entries stream=nb_frames -of csv=p=0 "$R/$n.mp4")" = 80
    ffmpeg -v error -xerror -i "$R/$n.mp4" -f null -
done
