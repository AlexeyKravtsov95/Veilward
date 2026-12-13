import { readFileSync as file, writeFileSync, mkdirSync, copyFileSync } from 'node:fs'
import { execFileSync } from 'node:child_process'
import { createHash } from 'node:crypto'
import { join } from 'node:path'
import assert from 'node:assert/strict'
const [runs, orig, dest] = process.argv.slice(2)
const hash = data => createHash('sha256').update(data).digest('hex')
const rgb = path => execFileSync('ffmpeg', ['-loglevel','error','-i',path,'-f','rawvideo','-pix_fmt','rgb24','-'], {maxBuffer:8000000})
const lines = ['aspect,case,changedPixels,totalPixels,maxChannelDelta,beforePngSHA256,afterPngSHA256']
const traces = ['aspect,trace,rows,sha256']
for (const aspect of ['20x9','16x10']) {
  const prior = join(runs,'Before',aspect)
  const paired = join(runs,'Paired',aspect)
  const rec = join(runs,'After',aspect)
  const dir = join(dest,aspect)
  mkdirSync(dir, {recursive:true})
  const frames = file(join(prior,'frames.csv'),'utf8')
  const rows = frames.trim().split('\n').map(l=>l.split(','))
  assert.equal(rows.length,56)
  assert.equal(rows.filter(row => row[0].endsWith('impact') && row[9]==='True' && +row[10]<1).length,13)
  assert.equal(frames,file(join(paired,'frames.csv'),'utf8'))
  assert.equal(frames,file(join(rec,'frames.csv'),'utf8'))
  assert.equal(frames,file(join(orig,aspect,'After/frames.csv'),'utf8').split('\n').slice(1).join('\n'))
  traces.push([aspect,'frames',rows.length,hash(frames)].join(','))
  for (const speed of [1,2]) {
    const trace = file(join(rec,'x'+speed,'combat.csv'),'utf8')
    assert.equal(trace,file(join(orig,aspect,'x'+speed+'.csv'),'utf8'))
    assert.equal(trace.trim().split('\n').length-1,480/speed)
    traces.push([aspect,'x'+speed,480/speed,hash(trace)].join(','))
  }
  for(const [stage,src] of [['before',prior],['after',paired],['video',rec]]) {
    for(const table of ['series','uploads','stats']) {
      const csv = file(join(src,table+'.csv'),'utf8')
      const data = csv.trim().split('\n').slice(1).map(l=>l.split(','))
      if (table==='series') {
        assert.equal(data.length,7)
        assert(data.every(r=>+r[1]===600 && +r[2]===(stage==='before'?1350:825) && +r[3]===0 && +r[4]>0))
      } else if (table==='uploads') {
        assert.deepEqual(data.map(r=>+r[2]),stage==='before'?[0,8,2,1,0]:[0,1,1,1,0])
        assert.deepEqual(data.map(r=>+r[3]),[0,128,264,312,0])
      } else {
        assert.equal(data.length,50)
        const base=file(join(prior,'stats.csv'),'utf8').trim().split('\n').slice(1)
        assert(data.every((r,i)=>r.slice(0,7).join(',')===base[i].split(',').slice(0,7).join(',')))
      }
      writeFileSync(join(dir,stage+'-'+table+'.csv'),csv)
    }
    if(stage!=='video') copyFileSync(join(src,'salvo.png'),join(dir,stage+'.png'))
  }
  for(const key of ['salvo',...rows.map(r=>r[0])]){
    const paths = [prior,paired].map(src=>join(src,key+'.png'))
    const [a,b] = paths.map(rgb)
    assert.equal(a.length,b.length)
    let change=0, max=0
    for(let i=0;i<a.length;i+=3) {
      if(a[i]===b[i] && a[i+1]===b[i+1] && a[i+2]===b[i+2]) continue
      change++
      max=Math.max(max,Math.abs(a[i]-b[i]),Math.abs(a[i+1]-b[i+1]),Math.abs(a[i+2]-b[i+2]))
    }
    lines.push([aspect,key,change,a.length/3,max,...paths.map(p=>hash(file(p)))].join(','))
  }
}
writeFileSync(join(dest,'pixels.csv'),lines.join('\n')+'\n')
writeFileSync(join(dest,'traces.csv'),traces.join('\n')+'\n')
