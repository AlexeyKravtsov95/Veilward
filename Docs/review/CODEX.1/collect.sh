#!/bin/bash
# Запуск из корня проекта после двух пересборок и всех проверок.
set -eu
d=TestResults/CODEX.1
out=Docs/review/CODEX.1
for report in EditFinal PlayFinal checkC guideD; do
    python3 Scripts/verify_unity_test_results.py "$d/$report.xml"
    sed -E 's|/Users/[^/[:space:]<>]+|/Users/USER|g' "$d/$report.xml" | gzip -n -9 > "$out/$report.xml.gz"
done
cp "$d/static-final.txt" "$out/static.txt"
cp "$d/inspector/16x10/Russian/inspection.txt" "$out/inspection.txt"
if test -f "$d/before/20x9-menu.png"; then
    cwebp -quiet -q 94 -m 5 "$d/before/20x9-menu.png" -o "$out/before-20x9-menu.webp"
fi
for frame in guideD/20x9-menu guideD/20x9-Russian-flame-1 guideD/16x10-Russian-magma-1 \
    guideD/16x9-English-magma-3 guideD/16x10-Russian-tide-2-reaction guideD/compact-English-gale-3 \
    guideD/phone-Russian-wildfire-3 inspector/16x10/Russian/armored-inspect inspector/16x10/English/armored-inspect; do
    name=$(echo "$frame" | sed -e 's|^guideD/||' -e 's|/|-|g')
    cwebp -quiet -q 94 -m 5 "$d/$frame.png" -o "$out/$name.webp"
done
ffmpeg -v error -y -framerate 10 -i "$d/guideD/film/%03d.jpg" -c:v libx264 -pix_fmt yuv420p -crf 15 \
    -movflags +faststart "$out/guide.mp4"
ffprobe -v error -select_streams v:0 -show_entries stream=codec_name,width,height,nb_frames,duration "$out/guide.mp4"
