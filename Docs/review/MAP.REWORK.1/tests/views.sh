#!/bin/bash
# Только компоновка и уменьшение кадров ревью. Входные JPG и игровые ассеты не изменяются.
set -eu
cd "${1:-Docs/review/MAP.REWORK.1}"
mkdir -p views
pair() {
    ffmpeg -y -v error -i "$1" -i "$2" -filter_complex 'hstack,scale=1800:-2:flags=lanczos' -frames:v 1 -q:v 2 "views/$3.jpg"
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
        filters+="[${i}:v]crop=404:248:$x:$y[v$i];"
        i=$((i+1))
    done
    ffmpeg -y -v error "${inputs[@]}" -filter_complex "${filters}[v0][v1][v2]hstack=3[a];[v3][v4][v5]hstack=3[b];[a][b]vstack=2" -frames:v 1 -q:v 1 "views/$m-$name.jpg"
}
for m in 1 2 4; do
    for aspect in 20x9 16x10; do
        for shot in start wave360 full; do
            pair "before/$aspect/$m/$shot.jpg" "after/$aspect/$m/$shot.jpg" "$m-$aspect-$shot"
            ffmpeg -y -v error -i "after/$aspect/$m/$shot.jpg" -vf scale=640:-2:flags=lanczos -frames:v 1 -q:v 2 "views/$m-$aspect-$shot-small.jpg"
        done
    done
    pair "sketch$m.jpg" "after/20x9/$m/start.jpg" "$m-concept"
    x=318
    y=286
    if [ "$m" = 4 ]; then x=248; y=262; fi
    details gate "t6,$x,$y" "t16,$x,$y" "t30,$x,$y" "wave210,$x,$y" "wave270,$x,$y" "wave360,$x,$y"
    case $m in
        1) details route t170,648,290 t283,632,124 t434,908,84 t466,924,92 start,186,472 start,1028,472 ;;
        2) details route t170,478,222 t283,614,198 wave540,726,192 t370,812,138 t430,822,110 t468,908,88 ;;
        4) details route full,516,252 t370,920,226 t430,958,154 wave360,924,180 t538,714,56 t570,706,56 ;;
    esac
done
pair before/flyer.png after/flyer.png 2-flyer
