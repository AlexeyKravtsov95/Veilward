#!/bin/bash
# Сборка пар и вырезок только для ревью. Оригинальные кадры и Unity-ассеты остаются без изменений.
set -eu
cd "${1:-Docs/review/MAP.REWORK.3}"
mkdir -p views
pair() {
    ffmpeg -y -v error -i "$1" -i "$2" -filter_complex 'hstack,scale=1920:-2:flags=lanczos' -frames:v 1 -q:v 2 "views/$3.jpg"
}
details() {
    name="$1"
    shift
    inputs=()
    filters=""
    i=0
    for part in "$@"; do
        IFS=, read -r frame x y <<<"$part"
        inputs+=(-i "after/20x9/$m/$frame.jpg")
        filters+="[${i}:v]crop=382:246:$x:$y[v$i];"
        i=$((i+1))
    done
    ffmpeg -y -v error "${inputs[@]}" -filter_complex "${filters}[v0][v1][v2]hstack=3[a];[v3][v4][v5]hstack=3[b];[a][b]vstack=2" -frames:v 1 -q:v 1 "views/$m-$name.jpg"
}
for m in 8 9 10; do
    for aspect in 20x9 16x10; do
        for shot in start wave300 full; do
            pair "before/$aspect/$m/$shot.jpg" "after/$aspect/$m/$shot.jpg" "$m-$aspect-$shot"
            ffmpeg -y -v error -i "after/$aspect/$m/$shot.jpg" -vf scale=640:-2:flags=lanczos -frames:v 1 -q:v 2 "views/$m-$aspect-$shot-small.jpg"
        done
    done
    sips -s format jpeg "before/20x9/$m/sketch.svg" --out "views/$m-temp.jpg" >/dev/null
    pair "views/$m-temp.jpg" "after/20x9/$m/start.jpg" "$m-concept"
    unlink "views/$m-temp.jpg"
    case $m in
        8) details joints wave16,290,255 turn,740,213 full,590,340 hybrids,944,138 finish,940,180 leak,940,180 ;;
        9) details joints wave16,290,255 turn,478,222 wave300,560,159 hybrids,950,194 finish,950,204 leak,950,204 ;;
        10) details joints wave16,290,255 turn,478,222 boss,332,218 hybrids,925,117 finish,925,117 leak,925,117 ;;
    esac
done
echo 'aspect,map,ssim' > controls.csv
for a in 20x9 16x10; do
    for n in 1 3 5 7 return; do
        shot=start
        value=$(ffmpeg -i "before/$a/$n/$shot.jpg" -i "after/$a/$n/$shot.jpg" -filter_complex ssim -f null - 2>&1 | sed -n 's/.*All:\([0-9.]*\) .*/\1/p')
        test -n "$value"
        echo "$a,$n,$value" >> controls.csv
    done
done
for n in 8 9 10; do
    ffmpeg -y -v error -i "before/20x9/$n/hybrids.jpg" -i "after/20x9/$n/hybrids.jpg" \
      -filter_complex '[0:v]crop=460:296:838:74[a];[1:v]crop=460:296:838:74[b];[a][b]hstack' \
      -frames:v 1 -q:v 1 "views/$n-hybrids.jpg"
done
