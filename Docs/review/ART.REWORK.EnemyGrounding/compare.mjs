// Из корня проекта передать каталог с Baseline, After и исходными NUnit XML.
import { readFileSync, writeFileSync, mkdirSync, readdirSync } from 'node:fs'
import { execFileSync } from 'node:child_process'
import { join } from 'node:path'
import assert from 'node:assert/strict'
const dir = process.argv[2]
const out = join(dir, 'pack')
const run = (args, input) => execFileSync('ffmpeg', ['-loglevel', 'error', '-y', ...args], { input })
const offsets = new Map()
function alphaBase(name) {
  if (!offsets.has(name)) {
    const file = 'Assets/_Game/Art/Sprites/InkAndLanterns/' + name + '.png'
    const size = execFileSync('ffprobe', ['-v', 'error', '-show_entries', 'stream=width,height',
      '-of', 'csv=p=0', file]).toString().trim().split(',').map(Number)
    const alpha = run(['-i', file, '-vf', 'alphaextract,vflip', '-f', 'rawvideo', '-pix_fmt', 'gray', '-'])
    const first = alpha.findIndex(a => a >= 128)
    assert(first >= 0)
    const pivot = readFileSync(file + '.meta', 'utf8').match(/spritePivot: \{x: 0.5, y: ([.0-9]+)/)
    offsets.set(name, Math.floor(first / size[0]) - size[1] * Number(pivot[1]))
  }
  return offsets.get(name)
}
function distance([x, y], road) {
  return Math.min(...road.slice(1).map(([bx, by], i) => {
    const [ax, ay] = road[i], dx = bx - ax, dy = by - ay
    const t = Math.max(0, Math.min(1, ((x - ax)*dx + (y - ay)*dy) / (dx*dx + dy*dy)))
    return Math.hypot(x - ax - t*dx, y - ay - t*dy)
  }))
}
function project(csv) {
  const rows = readFileSync(csv, 'utf8').trim().split(/\r?\n/).slice(1).map(row => {
    const [label, x, y] = row.split(',')
    return [label, [Number(x), Number(y)]]
  })
  const select = label => rows.filter(([type]) => type === label).map(row => row[1])
  const road = select('road'), path = select('path'), feet = [], flyer = []
  rows.forEach(([name, pivot], i) => {
    if (!name.includes('Stride')) return
    const [tag, up] = rows[i + 1]
    assert.equal(tag, 'up')
    if (name.startsWith('Flyer')) { flyer.push([name, pivot, up]); return }
    const foot = pivot.map((v, j) => v + alphaBase(name) * (up[j] - v))
    feet.push({ name, foot, gap: distance(foot, road) })
  })
  return { road, path, feet, flyer }
}
function overlay(data, height) {
  const line = (points, color, width, dash = '') =>
    '<polyline points="' + points.join(' ') + '" fill="none" stroke="' + color +
    '" stroke-width="' + width + '" ' + dash + '/>'
  const svg = '<svg xmlns="http://www.w3.org/2000/svg" width="1600" height="' + height + '">' +
    line(data.path, '#fff3ce', 2, 'stroke-dasharray="6 4"') +
    line(data.road, '#10283d', 3) + line(data.road, '#1bf6ff', 1.5) +
    data.feet.map(({foot: [x,y]}) => '<circle cx="' + x + '" cy="' + y +
      '" r="3.7" fill="#ff6958" stroke="#291629" stroke-width="1.5"/>').join('') + '</svg>'
  return execFileSync('cairosvg', ['-', '-f', 'png', '-o', '-'], { input: svg })
}
const states = id => readFileSync(join(dir, id + '.xml'), 'utf8').split(/\r?\n/)
  .filter(line => /\.csv tick /.test(line)).map(line => line.replace(/^.*(20x9|16x10)\//, '$1/'))
const matched = states('Baseline')
assert.deepEqual(matched, states('After'))
assert.equal(matched.length, 38)
const results = ['aspect,frame,ground,beforeMeanPx,beforeMaxPx,afterMeanPx,afterMaxPx']
const crops = {
  portal:[300,464,268,236], exit:[300,464,268,236], bend:[470,424,486,254],
  bridge:[505,323,600,286], boss:[664,238,350,312], flyer:[494,268,402,256],
  windmill:[788,166,567,316], heart:[788,166,567,316], armor:[268,420,932,278]
}
for (const aspect of ['20x9', '16x10']) {
  const output = join(out, aspect)
  mkdirSync(output, {recursive:true})
  const h = aspect === '20x9' ? 720 : 1000
  const factor = h === 720 ? .7425 : 1
  const folder = id => join(dir, id, aspect)
  for (const file of readdirSync(folder('Baseline')).filter(x => x.endsWith('.png')).sort()) {
    const name = file.slice(0, -4)
    const [before, after] = ['Baseline','After'].map(id => project(join(folder(id), name + '.csv')))
    assert.deepEqual(before.road, after.road)
    assert.deepEqual(before.path, after.path)
    assert.deepEqual(before.flyer, after.flyer)
    assert.deepEqual(before.feet.map(e => e.name), after.feet.map(e => e.name))
    const stats = ({feet}) => [feet.reduce((sum,e) => sum + e.gap, 0) / feet.length,
      Math.max(...feet.map(e => e.gap))].map(x => x.toFixed(3))
    results.push([aspect, name, after.feet.length, ...stats(before), ...stats(after)].join(','))
    const inputs = ['Baseline','After'].flatMap(id => ['-i',join(folder(id), file)])
    const pair = (filter, dest) => run([...inputs, '-filter_complex', filter, '-frames:v','1', '-q:v','2', join(output, dest)])
    pair('[0:v][1:v]hstack=2,format=yuvj444p', name + '.jpg')
    if (crops[name]) {
      const [x,y,w,ht] = crops[name]
      const rect = [w*factor,ht*factor,800+(x-800)*factor,h/2+(y-500)*factor].map(Math.round).join(':')
      const mode = name === 'armor' ? 'vstack' : 'hstack'
      pair('[0]crop='+rect+'[a];[1]crop='+rect+'[b];[a][b]'+mode+',scale=iw*2:ih*2:flags=lanczos', name+'-detail.png')
    }
    if (['armor','bend'].includes(name)) {
      for (const [i,id] of ['Baseline','After'].entries()) {
        const input = join(folder(id),file)
        run(['-i',input,'-i','pipe:0','-filter_complex','overlay=format=rgb','-frames:v','1',
          join(dir,id+'-projection.png')], overlay(i === 0 ? before : after, h))
      }
      const rect = h === 720 ? '820:300:375:226' : '1060:410:248:319'
      run(['-i',join(dir,'Baseline-projection.png'),'-i',join(dir,'After-projection.png'),
        '-filter_complex','[0]crop='+rect+'[a];[1]crop='+rect+'[b];[a][b]vstack',
        '-frames:v','1',join(output,name+'-axis.png')])
    }
  }
}
writeFileSync(join(out,'contacts.csv'),results.join('\n')+'\n')
writeFileSync(join(out,'states.txt'),matched.join('\n')+'\n')
for (const aspect of ['20x9','16x10']) run(['-framerate','15','-start_number','1','-i',join(dir,'After',aspect,'clip/frame-%03d.png'),
  '-c:v','libx264','-threads','3','-crf','16','-pix_fmt','yuv420p','-movflags','+faststart',join(out,aspect,'sanctuary.mp4')])
