#!/bin/bash
set -eu
d=TestResults/MF1
for size in 20x9 16x10; do
 mkdir -p "$d/video/$size"
 for n in {1..10}; do
  path="$d/final/$size/$n"
  out="$d/video/$size/$n.mp4"
  ffmpeg -y -nostdin -loglevel error -framerate 10 -pattern_type glob -i "$path/frames/*.jpg" \
      -c:v libx264 -threads 4 -pix_fmt yuv420p -preset veryfast -crf 21 -movflags +faststart "$out"
  ffprobe -v error -show_entries stream=codec_name,width,height,nb_frames,duration -of csv "$out"
 done
done
