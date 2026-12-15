#!/bin/bash
set -eu
d="$PWD/TestResults/ART.POLISH.1"
film="$d/Polish/20x9/Russian/film"
ffmpeg -v error -y -framerate 30 -i "$film/armored/%03d.png" -framerate 30 -i "$film/warden/%03d.png" \
    -filter_complex "[0:v][1:v]concat=n=2:v=1:a=0[v]" -map '[v]' -c:v libx264 -preset fast -crf 15 \
    -pix_fmt yuv420p -movflags +faststart "$d/armor.mp4"
ffprobe -v error -show_entries stream=codec_name,width,height,avg_frame_rate,duration,nb_frames \
    -of default=noprint_wrappers=1 "$d/armor.mp4"
ffmpeg -nostdin -v error -xerror -i "$d/armor.mp4" -f null -
