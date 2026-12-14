#!/bin/bash
# Сборка пар и вырезок только для ревью. Оригинальные кадры и Unity-ассеты остаются без изменений.
set -eu
cd "${1:-Docs/review/MAP.REWORK.2}"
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
for m in 5 6 7; do
    for aspect in 20x9 16x10; do
        for shot in start wave270 full; do
            pair "before/$aspect/$m/$shot.jpg" "after/$aspect/$m/$shot.jpg" "$m-$aspect-$shot"
            ffmpeg -y -v error -i "after/$aspect/$m/$shot.jpg" -vf scale=640:-2:flags=lanczos -frames:v 1 -q:v 2 "views/$m-$aspect-$shot-small.jpg"
        done
    done
    sips -s format jpeg "before/20x9/$m/sketch.svg" --out "views/$m-temp.jpg" >/dev/null
    pair "views/$m-temp.jpg" "after/20x9/$m/start.jpg" "$m-concept"
    unlink "views/$m-temp.jpg"
    details gate wave6,298,254 wave16,298,254 wave30,298,254 wave216,414,246 wave270,544,196 wave360,770,250
    case $m in
        5) details edge full,376,302 full,952,88 hybrids,894,114 turn,900,120 finish,900,120 leak,900,120 ;;
        6) details edge full,482,217 full,952,194 hybrids,892,144 turn,900,138 finish,900,138 leak,900,138 ;;
        7) details edge full,622,254 full,906,200 hybrids,936,185 turn,934,188 finish,934,188 leak,934,188 ;;
    esac
done
echo 'aspect,map,ssim' > controls.csv
for a in 20x9 16x10; do
    for n in 1 2 3 4 8 return; do
        shot=start
        if [ "$n" = 2 ]; then shot=full; fi
        value=$(ffmpeg -i "before/$a/$n/$shot.jpg" -i "after/$a/$n/$shot.jpg" -filter_complex ssim -f null - 2>&1 | sed -n 's/.*All:\([0-9.]*\) .*/\1/p')
        test -n "$value"
        echo "$a,$n,$value" >> controls.csv
    done
done
for n in 5 6 7; do
    ffmpeg -y -v error -i "before/20x9/$n/hybrids.jpg" -i "after/20x9/$n/hybrids.jpg" \
      -filter_complex '[0:v]crop=460:296:838:74[a];[1:v]crop=460:296:838:74[b];[a][b]hstack' \
      -frames:v 1 -q:v 1 "views/$n-hybrids.jpg"
done
