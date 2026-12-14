import fs from 'node:fs'
const root = 'Docs/review/MAP.REWORK.3/before'
const art = [
  ['#337480','#7e8795','#344650','M298 401L449 270L1218 221L1304 397L1226 509L437 563L303 529Z',
   '<path fill="#3ec3ca" d="M296 388L409 281L1230 212V255L449 302L321 492ZM533 566L1058 533L993 655H582Z"/><path stroke="#b48b52" stroke-width="16" d="M520 273V166H728V260M950 240V135H1202V227M774 258l-20-45 133-30 20 50"/>'],
  ['#be755b','#746969','#6c3530','M317 370L436 240L1009 214L1237 249L1306 428L1165 501L934 486L749 537L399 508Z',
   '<circle cx="298" cy="199" r="52" fill="#ffda92"/><path fill="#723b3a" d="M570 222L760 182V127H849V171L1302 122V76H1401V105L1600 81V286Z"/><path fill="#c63720" d="M516 518h45v82l-24 27-21-19ZM1106 505h38v100l-38-12Z"/>'],
  ['#201c50','#616389','#342951','M339 330L488 262L751 215L827 231L978 188L1233 195L1317 413L1086 485L934 469L832 528L470 518Z',
   '<path fill="#9cc8ff" d="M1202 0L927 135L965 130L785 234L875 152L820 166L1044 0Z"/><path fill="#bba88b" d="M441 268V125H415V97H566V134H497V245ZM1196 189V129H1240V210ZM902 507l-13 51 24-13-7 51 37-77Z"/>']
]
for (const [aspect,h] of [['20x9',720],['16x10',1000]]) for (const map of [8,9,10]) {
  const dir = root+'/'+aspect+'/'+map
  const [sky,land,rim,contour,detail] = art[map-8]
  const points = fs.readFileSync(dir+'/map.csv','utf8').trim().split(/\r?\n/).slice(1).map(l=>l.split(','))
  const route = points.filter(p=>p[0]==='path').map(p=>p.slice(3).join(',')).join(' ')
  const s = h===720 ? 1 : 1000/720*1.6/1.65
  const svg = '<svg xmlns="http://www.w3.org/2000/svg" width="1600" height="'+h+'">'
  const line = (dy,w,c,alpha=1)=>`<polyline transform="translate(0 ${dy*s})" points="${route}" fill="none" stroke="${c}" stroke-opacity="${alpha}" stroke-width="${w*s}" stroke-linejoin="round" stroke-linecap="round"/>`
  let layout = svg+`<image width="1600" height="${h}" href="data:image/jpeg;base64,${fs.readFileSync(dir+'/start.jpg').toString('base64')}"/>
<g id="hud-input" fill="#d63485" fill-opacity=".29" stroke="#ff80ba">
<rect width="1600" height="${116*s}"/><rect y="${116*s}" width="${454*s}" height="${102*s}"/>
<rect x="${1600-130*s}" width="${130*s}" height="${242*s}"/>
<rect x="${1600-220*s}" y="${h-154*s}" width="${220*s}" height="${154*s}"/></g>
<g id="flight-health">${line(-48,108,'#f08950',.35)}</g><g id="road">${line(0,55,'#ffd13c',.48)}</g>`
  let sketch = svg+`<rect id="sky" width="1600" height="720" fill="${sky}"/><path id="rim" transform="translate(0 74)" fill="${rim}" d="${contour}"/><g id="landmarks">${detail}</g><path id="ground" fill="${land}" d="${contour}"/><g id="route">${line(0,49,'#312a34')}${line(0,42,'#ebc8a7')}</g>`
  for(const [type,,,x,y] of points) {
    if(type==='path') continue
    const g = `<g transform="translate(${x} ${y}) scale(${s})">`
    layout+=g+(type==='cell'?
      '<path d="M-34 -17 l61 -5 8 39 -61 5Z" fill="#33eded" fill-opacity=".22" stroke="#8affff"/><circle r="12" fill="#a2ffff" opacity=".7"/><path d="M-33 10 V-105 H33 V10" fill="#65c6ff" stroke="#a2ffff" fill-opacity=".12"/>':
      '<rect x="-52" y="-141" width="104" height="175" rx="14" fill="#9057d6" fill-opacity=".24" stroke="white" stroke-width="2"/>')+'</g>\n'
    sketch+=g+({cell:'<ellipse rx="23" ry="15" fill="#9da69f" stroke="#e9ddab"/>',portal:'<path d="M-25 -108L-22 -15L21 23L22 -73Z" fill="#ac44ed"/><path stroke="#682b21" stroke-width="12" d="M-25 -10V-114M21 25V-80M-45 -134L43 -64"/>',heart:`<path fill="${rim}" d="${['M-32 -54Q13 -133 69 -58V14H29V-44Z','M-22 -26V-54H11V-44H38V-63H71V15H20Z','M-28 -83L72 -92V19H35V-65H-28Z'][map-8]}"/><path d="M0 -63L15 -36L0 -10L-15 -36Z" fill="#55ffe2" stroke="#ffda86" stroke-width="4"/>`})[type]+'</g>'
  }
  fs.writeFileSync(dir+'/layout.svg',layout+'</svg>\n')
  if(h===720) fs.writeFileSync(dir+'/sketch.svg',sketch+'</svg>\n')
}
