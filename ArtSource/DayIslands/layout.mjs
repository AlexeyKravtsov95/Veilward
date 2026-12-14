// SVG-разметка поверх исходного кадра. Координаты сняты Camera.WorldToScreenPoint в Play Mode.
import fs from 'node:fs'
const root = process.argv[2] || 'Docs/review/MAP.REWORK.1/before'
for (const [aspect,h] of [['20x9',720],['16x10',1000]]) {
  for (const map of [1,2,4]) {
    const dir = root+'/'+aspect+'/'+map
    const points = fs.readFileSync(dir+'/map.csv','utf8').trim().split(/\r?\n/).slice(1).map(l => l.split(','))
    const s = h === 720 ? 1 : 1000/720*1.6/1.65
    const image = fs.readFileSync(dir+'/start.jpg').toString('base64')
    let svg = `<svg xmlns="http://www.w3.org/2000/svg" width="1600" height="${h}">
<image width="1600" height="${h}" href="data:image/jpeg;base64,${image}"/>
<g fill="#e05299" fill-opacity=".29" stroke="#ff80ba">
<rect width="1600" height="${116*s}"/><rect y="${116*s}" width="${454*s}" height="${102*s}"/>
<rect x="${1600-130*s}" width="${130*s}" height="${242*s}"/>
<rect x="${1600-220*s}" y="${h-154*s}" width="${220*s}" height="${154*s}"/></g>\n`
    const path = points.filter(p=>p[0]==='path').map(p=>p.slice(3).join(',')).join(' ')
    for(const [dy,w,c] of [[-48,105,'#f08950'],[0,53,'#ffd13c']])
      svg+=`<polyline transform="translate(0 ${dy*s})" points="${path}" fill="none" stroke="${c}" stroke-opacity=".42" stroke-width="${w*s}" stroke-linejoin="round" stroke-linecap="round"/>\n`
    for(const [type,,,x,y] of points) {
      if(type==='path') continue
      svg+=`<g transform="translate(${x} ${y}) scale(${s})">`+(type==='cell'?
        '<path d="M-34 -17 l61 -5 8 39 -61 5Z" fill="#33eded" fill-opacity=".22" stroke="#8affff"/><circle r="7" fill="#a2ffff"/><path d="M-26 5 V-92 H26 V5" fill="#65c6ff" fill-opacity=".09"/>':
        '<rect x="-72" y="-145" width="144" height="174" rx="22" fill="#9057d6" fill-opacity=".24" stroke="white" stroke-width="2"/>')+'</g>\n'
    }
    fs.writeFileSync(dir+'/layout.svg',svg+'</svg>\n')
  }
}
