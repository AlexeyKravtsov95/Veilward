// Композиционная проба. Ось и зоны входа / выхода берутся из игрового окна.
import fs from 'node:fs'
import {execFileSync} from 'node:child_process'
const art = 'Assets/_Game/Art/Textures/Battlefield/'
const root = 'Docs/review/MAP.REWORK.1'
for (const [map, key] of [[1,'Sanctuary'],[2,'Bridge'],[4,'Garden']]) {
  const csv = fs.readFileSync(root+'/before/20x9/'+map+'/map.csv','utf8').trim().split(/\r?\n/).slice(1).map(l => l.split(','))
  const route = csv.filter(p=>p[0]==='path').map(p=>p.slice(3).join(',')).join(' ')
  const sprite = (id,x,y,w,h) => `<image x="${x}" y="${y}" width="${w}" height="${h}" preserveAspectRatio="none" href="data:image/png;base64,${fs.readFileSync(art+key+'Day'+id+'.png').toString('base64')}"/>`
  let svg = '<svg xmlns="http://www.w3.org/2000/svg" width="1600" height="720">' + sprite('Sky',-88,-138,1776,996)
  if (map === 2) {
    svg+='<clipPath id="a"><rect width="790" height="720"/></clipPath><clipPath id="b"><rect x="880" width="720" height="720"/></clipPath>'
    svg+='<g clip-path="url(#a)">'+sprite('Land',290,143,1020,524)+'</g><g clip-path="url(#b)">'+sprite('Land',361,92,1020,575)+'</g>'
    svg+='<path d="M715 374L950 355" stroke="#573d33" stroke-width="68"/>'
  } else svg+=map===1?sprite('Land',214,90,1172,620):sprite('Land',261,108,1078,544)
  for(const [color,width] of [['#343c49',46],['#f1cb94',40]])
    svg+=`<polyline points="${route}" fill="none" stroke="${color}" stroke-width="${width}" stroke-linejoin="round"/>`
  for(const [id,,,x,y] of csv){
    if(id==='portal') svg+=`<g transform="translate(${x} ${y})"><path d="M-25 -108L-22 -15L21 23L22 -73Z" fill="#8042ba"/><path stroke="#982f16" stroke-width="12" d="M-25 -10V-114M21 25V-80M-45 -134L43 -64"/></g>`
    if(id==='heart') svg+=`<g transform="translate(${x} ${y})"><ellipse cy="-20" rx="57" ry="38" fill="#a26233"/><path d="M0 -94L20 -53L0 -16L-20 -53Z" fill="#55ffe2" stroke="#ffda86" stroke-width="5"/></g>`
  }
  const file='TestResults/MAP1/sketch'+map+'.svg'
  fs.writeFileSync(file,svg+'</svg>')
  execFileSync('sips',['-s','format','jpeg',file,'--out',root+'/sketch'+map+'.jpg'])
  fs.unlinkSync(file)
}
