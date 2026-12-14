// Разметка и отдельные слои эскиза из CSV штатной камеры. SVG автономен для просмотра в браузере.
import fs from 'node:fs'
const root = 'Docs/review/MAP.REWORK.2/before'
for (const [aspect, h] of [['20x9',720], ['16x10',1000]]) {
  for (const [map, tint, rock, outline] of [
    [5,'#488575','#354857','M300 290Q340 180 510 192L1170 140Q1390 195 1315 446L1150 508L910 513L610 562L313 533Z'],
    [6,'#626c91','#272b4d','M318 306L493 214L620 197L829 182L996 203L1240 170L1340 289L1324 459L1090 526L828 505L535 555L354 501Z'],
    [7,'#506871','#253745','M347 345L520 310L610 220L817 239L960 292L1133 216L1273 227L1241 397L1022 515L815 511L680 428L435 509L334 478Z']
  ]) {
    const dir = root+'/'+aspect+'/'+map
    const points = fs.readFileSync(dir+'/map.csv','utf8').trim().split(/\r?\n/).slice(1).map(l => l.split(','))
    const s = h === 720 ? 1 : 1000/720*1.6/1.65
    const route = points.filter(p=>p[0]==='path').map(p=>p.slice(3).join(',')).join(' ')
    const line = (dy,w,c,opacity)=>`<polyline transform="translate(0 ${dy*s})" points="${route}" fill="none" stroke="${c}" stroke-opacity="${opacity}" stroke-width="${w*s}" stroke-linejoin="round" stroke-linecap="round"/>`
    let svg = `<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" width="1600" height="${h}">
<image width="1600" height="${h}" xlink:href="data:image/jpeg;base64,${fs.readFileSync(dir+'/start.jpg').toString('base64')}"/>
<g id="hud" fill="#e05299" fill-opacity=".29" stroke="#ff80ba">
<rect width="1600" height="${116*s}"/><rect y="${116*s}" width="${454*s}" height="${102*s}"/>
<rect x="${1600-130*s}" width="${130*s}" height="${242*s}"/>
<rect x="${1600-220*s}" y="${h-154*s}" width="${220*s}" height="${154*s}"/></g>
<g id="air">${line(-48,108,'#f08950',.35)}</g><g id="road">${line(0,55,'#ffd13c',.48)}</g>`
    let sketch = `<svg xmlns="http://www.w3.org/2000/svg" width="1600" height="720">
<rect width="1600" height="720" fill="${['#c7dbd5','#222946','#829da5'][map-5]}"/>
<g id="skyline" fill="${rock}">${[
      '<path opacity=".36" d="M0 158Q159 45 367 237L467 344L0 411ZM1600 150L1200 300L1600 440Z"/><path d="M110 449L139 320L168 449M175 500L217 378L260 500Z"/>',
      '<circle cx="293" cy="210" r="73" fill="#eee7da"/><path stroke="#717898" fill="none" stroke-width="29" d="M150 443V231Q150 87 292 87M328 92Q435 123 435 226V339"/>',
      '<path d="M0 520L180 192L270 384L560 475L952 236L1060 72L1090 138L1110 123L1380 436L1473 305L1600 553V720H0Z"/>'
    ][map-5]}</g>
<g id="cliff"><path d="${outline}" transform="translate(0 72)" fill="${rock}"/></g>
<path id="ground" d="${outline}" fill="${tint}"/>
<g id="rim" fill="#84c2c6">${[
      '<path d="M410 538l60 7-25 122h-34ZM1080 506l80-9-27 121h-34Z"/>',
      '<path fill="#8e9dc0" d="M558 232v-85l40 12v73ZM461 524l62-52 28 40-59 31ZM1150 472l54-12 21 24-66 16Z"/>',
      '<path fill="#d59949" d="M561 293v-90l-106 36 96-3ZM1199 274v-86l-87 30 80 6Z"/>'
    ][map-5]}</g><g id="route">${line(0,49,'#222936',1)}${line(0,42,'#edc79b',1)}</g>`
    for(const [type,,,x,y] of points) {
      if(type==='path') continue
      const group = `<g transform="translate(${x} ${y}) scale(${s})">`
      svg+=group+(type==='cell'?
        '<path d="M-34 -17 l61 -5 8 39 -61 5Z" fill="#33eded" fill-opacity=".22" stroke="#8affff"/><circle r="12" fill="#a2ffff" opacity=".7"/><path d="M-33 10 V-105 H33 V10" fill="#65c6ff" stroke="#a2ffff" fill-opacity=".12"/>':
        '<rect x="-52" y="-141" width="104" height="175" rx="14" fill="#9057d6" fill-opacity=".24" stroke="white" stroke-width="2"/>')+'</g>\n'
      if(type==='portal') sketch+=group+'<path d="M-25 -108L-22 -15L21 23L22 -73Z" fill="#8042ba"/><path stroke="#982f16" stroke-width="12" d="M-25 -10V-114M21 25V-80M-45 -134L43 -64"/></g>'
      if(type==='heart') sketch+=group+`<path fill="${rock}" d="${['M-61 -65L-6 -109L42 -70L-34 -57V13H-56Z','M-52 15V-66L-22 -83V-44L12 -52L16 -29L-29 -15V15Z','M10 -19L33 -80H61V20H12Z'][map-5]}"/><path d="M0 -63L15 -36L0 -10L-15 -36Z" fill="#55ffe2" stroke="#ffda86" stroke-width="4"/></g>`
    }
    fs.writeFileSync(dir+'/layout.svg',svg+'</svg>\n')
    if(h===720) fs.writeFileSync(dir+'/sketch.svg',sketch+'</svg>\n')
  }
}
