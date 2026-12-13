// node media.mjs <каталог с Baseline, After и Solo>. Только кадрирование и кодирование фактических кадров Game View.
import { readFileSync, mkdirSync, copyFileSync } from 'node:fs'
import { execFileSync } from 'node:child_process'
import { join, dirname } from 'node:path'
import { fileURLToPath } from 'node:url'
import assert from 'node:assert/strict'
const dir = process.argv[2]
const out = dirname(fileURLToPath(import.meta.url))
const run = args => execFileSync('ffmpeg', ['-loglevel', 'error', '-y', ...args])
for (const aspect of ['20x9','16x10']) {
  const dest = join(out, aspect)
  mkdirSync(dest, {recursive:true})
  const frames = join(dir,'After',aspect,'frames.csv')
  assert.equal(readFileSync(frames,'utf8'),readFileSync(join(dir,'Baseline',aspect,'frames.csv'),'utf8'))
  copyFileSync(frames,join(dest,'frames.csv'))
  const rows = readFileSync(frames,'utf8').trim().split(/\r?\n/).map(row => row.split(','))
  assert.equal(new Set(rows.map(r => r[0])).size,40)
  const crops = join(dir,'crops',aspect)
  mkdirSync(crops,{recursive:true})
  const size = aspect === '20x9' ? 100 : 128
  for (const [j,stage] of ['Baseline','After'].entries()) {
    const source = join(dir,stage,aspect)
    const folder = join(dest,stage)
    mkdirSync(folder,{recursive:true})
    copyFileSync(join(source,'stats.csv'),join(folder,'stats.csv'))
    for (const [i,[name,,,,x,y]] of rows.entries()) {
      const file = join(source,name+'.png')
      execFileSync('cwebp',['-quiet','-q','95',file,'-o',join(folder,name+'.webp')])
      const index = Math.floor(i/4)*8 + 4*j + i%4
      run(['-i',file,'-vf',`crop=${size}:${size}:${x}-${size/2}:${y}-${size/2},scale=iw*3:ih*3:flags=neighbor`,join(crops,index+'.png')])
    }
  }
  for (let i=0;i<10;i++) {
    run(['-start_number',String(8*i),'-i',join(crops,'%d.png'),'-vf','tile=4x2:padding=3:color=#1a1822','-frames:v','1',join(dest,rows[4*i][0].split('-')[0]+'.png')])
  }
  run(['-i',join(crops,'%d.png'),'-vf',"select='eq(mod(n,4),1)',tile=2x3:padding=3:color=#1a1822",'-frames:v','1',join(dest,'flight.png')])
  for (const speed of [1,2]) {
    const source = join(dir,'After',aspect,'x'+speed)
    const trace = readFileSync(join(source,'combat.csv'),'utf8').trim().split(/\r?\n/).slice(1).map(row => row.split(',').map(Number))
    assert.equal(trace.length,480/speed)
    assert(trace.every(([frame,tick,rate],i) => frame===i && rate===speed && tick===trace[0][1]+Math.ceil(i*speed/2)))
    assert(trace.some(row=>row[6]>1) && trace.some(row=>row[7]>0))
    copyFileSync(join(source,'combat.csv'),join(dest,'x'+speed+'.csv'))
    run(['-framerate','60','-i',join(source,'%04d.jpg'),'-frames:v',String(trace.length),'-c:v','libx264','-preset','fast','-crf','15','-pix_fmt','yuv420p','-movflags','+faststart',join(dest,'x'+speed+'.mp4')])
  }
}
for (const aspect of ['20x9','16x10']) {
  const dest = join(out,aspect)
  const solo = join(dir,'Solo',aspect)
  copyFileSync(join(solo,'frames.csv'),join(dest,'solo.csv'))
  const rect = aspect==='20x9' ? '320:172:865:250' : '432:232:888:346'
  const inputs = []
  for (const phase of ['launch','flight','impact','dust']) {
    const file = join(solo,'solo-'+phase+'.png')
    execFileSync('cwebp',['-quiet','-q','95',file,'-o',join(dest,'After','solo-'+phase+'.webp')])
    inputs.push('-i',file)
  }
  const filter = ['a','b','c','d'].map((name,i)=>`[${i}]crop=${rect}[${name}];`).join('')
  run([...inputs,'-filter_complex',filter+'[a][b][c][d]xstack=inputs=4:layout=0_0|w0_0|0_h0|w0_h0,scale=iw*2:ih*2:flags=neighbor',join(dest,'solo.png')])
}
copyFileSync(join(dir,'After','20x9','x2','0232.jpg'),join(out,'20x9','dense.jpg'))
