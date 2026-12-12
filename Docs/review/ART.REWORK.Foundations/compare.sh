#!/bin/bash
# Исходные PNG получены непосредственно из Game View. Координаты в points.csv от левого верхнего угла.
set -eu
d=${1:?Укажите каталог прогонов Baseline и After}
out=${2:?Укажите каталог для сравнений}
for a in 20x9 16x10; do
  dest="$out/$a"
  mkdir -p "$dest"
  for f in points.csv cells.csv; do
    cmp "$d/Baseline/$a/$f" "$d/After/$a/$f"
    cp "$d/After/$a/$f" "$dest/"
  done
  for run in Baseline After; do
    cp "$d/$run/$a/profile.txt" "$dest/$run-profile.txt"
    cp "$d/$run/$a/render.csv" "$dest/$run-render.csv"
  done
  for shot in lineup-1 lineup-2 lineup-3 bridge terrace-four all-cells garden ruins preview selected upgrade lineup-180 wave-170; do
    suffix=
    case $shot in lineup-180|wave-170) suffix=-wave;; esac
    ffmpeg -y -v error -i "$d/Baseline$suffix/$a/$shot.png" -i "$d/After$suffix/$a/$shot.png" \
      -filter_complex hstack -frames:v 1 -q:v 2 -pix_fmt yuvj444p "$dest/$shot.jpg"
  done

  for sheet in comparison levels; do
    w=170; bottom=42; h=100; zoom=2
    if [ "$a" = 20x9 ]; then w=128; bottom=32; h=76; fi
    if [ "$sheet" = levels ]; then
      h=256
      if [ "$a" = 20x9 ]; then h=192; fi
    fi
    margin=132; top=86; step=$((w*zoom+8)); row=$((h*zoom+4))
    width=$((margin+6*step+12)); height=$((top+3*row+44))
    if [ "$sheet" = comparison ]; then height=$((height+3*row)); fi
    base="$d/$a-$sheet"
    printf '<svg xmlns="http://www.w3.org/2000/svg" width="%d" height="%d"><rect width="100%%" height="100%%" fill="#121d30"/><g font-family="Arial" font-weight="bold" text-anchor="middle" fill="#f3e7d4" font-size="29">' "$width" "$height" > "$base.svg"
    args=()
    filters=
    tiles=
    layout=
    n=0
    for level in 1 2 3; do
      for run in Baseline After; do
        if [ "$sheet" = levels ] && [ "$run" = Baseline ]; then continue; fi
        args+=(-i "$d/$run/$a/lineup-$level.png")
        filters+="[$n:v]split=6"
        for col in 0 1 2 3 4 5; do filters+="[s${n}_$col]"; done
        filters+=";"
        y=$((top + row*n + (level-1)*12))
        label="L$level"
        color="#f4cc83"
        if [ "$sheet" = comparison ]; then
          if [ "$run" = Baseline ]; then label+="  ДО"; color="#a9bacd"; else label+="  ПОСЛЕ"; fi
        fi
        printf '<text x="66" y="%d" font-size="21" fill="%s">%s</text>' "$((y+row/2+6))" "$color" "$label" >> "$base.svg"
        col=0
        while IFS=, read -r name cx cy; do
          if [ "$name" = family ]; then continue; fi
          # У двух башен широкий левый скат крыши, у Stone справа выступает молот.
          case "$name" in tide|gale) cx=$((cx-6));; stone) cx=$((cx+3));; esac
          x=$((margin+step*col))
          if [ $n = 0 ]; then
            printf '<text x="%d" y="55">%s</text>' "$((x+step/2))" "$(echo "$name" | tr '[:lower:]' '[:upper:]')" >> "$base.svg"
          fi
          filters+="[s${n}_$col]crop=$w:$h:$((cx-w/2)):$((cy+bottom-h)),scale=iw*$zoom:ih*$zoom:flags=lanczos,format=rgba[t${n}_$col];"
          tiles+="[t${n}_$col]"
          layout+="|${x}_${y}"
          col=$((col+1))
        done < "$dest/points.csv"
        n=$((n+1))
      done
    done
    echo '</g></svg>' >> "$base.svg"
    cairosvg "$base.svg" -o "$base.png"
    ffmpeg -y -v error "${args[@]}" -i "$base.png" -filter_complex \
      "${filters}${tiles}xstack=inputs=$((6*n)):layout=${layout#|}:fill=0x121d30@0[grid];[$n:v][grid]overlay=0:0:format=rgb" \
      -frames:v 1 "$dest/$sheet.png"
  done
done

# Одинаковая область террасы в двух прогонах, без изменения камеры.
for a in 20x9 16x10; do
  rect=532:248:580:364
  if [ "$a" = 20x9 ]; then rect=400:186:634:268; fi
  ffmpeg -y -v error -i "$d/Baseline/$a/terrace-four.png" -i "$d/After/$a/terrace-four.png" \
    -filter_complex "[0]crop=${rect}[b];[1]crop=${rect}[c];[b][c]hstack,scale=iw*2:ih*2:flags=lanczos" \
    -frames:v 1 "$out/$a/terrace.png"
done
