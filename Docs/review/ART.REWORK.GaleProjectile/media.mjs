// node media.mjs <каталог прогонов>. Источники — только PNG/JPG из Game View.
import { readFileSync, writeFileSync, mkdirSync, copyFileSync } from 'node:fs'
import { execFileSync } from 'node:child_process'
import { join, dirname } from 'node:path'
import { fileURLToPath } from 'node:url'
import assert from 'node:assert/strict'
const dir = process.argv[2]
const out = dirname(fileURLToPath(import.meta.url))
const run = args => execFileSync('ffmpeg', ['-loglevel','error','-y', ...args])
const csv = path => readFileSync(path,'utf8').trim().split(/\r?\n/).map(line => line.split(','))
const episodes = ['solo','flyer','L1','armor','swarm','bend','boss','lethal','L2','L3','terrace','volley','grass','mixed','lost']
const phases = ['launch','flight','impact','fade']
const header = 'phase,tick,level,enemyId,effectX,effectY,enemies,bodyX,bodyY,alive,distancePx,kills,gold,hp,towerId'
const videos = ['aspect,speed,width,height,rate,frames']
const impacts = ['aspect,case,tick,enemyId,alive,beforePx,afterPx']
for (const aspect of ['20x9','16x10']) {
  const dest = join(out, aspect)
  const crops = join(dir,'crops',aspect)
  mkdirSync(crops,{recursive:true})
  const stages = ['Baseline','After']
  const data = stages.map(stage => {
    const source = join(dir,stage,aspect)
    const folder = join(dest,stage)
    mkdirSync(folder,{recursive:true})
    const frames = csv(join(source,'frames.csv'))
    assert.equal(frames.length,episodes.length*4)
    writeFileSync(join(folder,'frames.csv'),[header,...frames.map(row=>row.join(','))].join('\n')+'\n')
    for (const prefix of ['full-', 'mixed-']) {
      const stats = csv(join(source,prefix+'stats.csv')).slice(1)
      const series = csv(join(source,prefix+'series.csv')).slice(1)
      assert.equal(series.length,7)
      assert(series.every(r=> +r[2] === (stage==='After' ? 450 : 0) && +r[3]===0 && +r[4]>0))
      for (const phase of ['idle','launch','flight','impact','clear']) {
        const samples = stats.filter(r => r[0]===phase)
        assert.equal(samples.length,10)
        const active = !['idle','clear'].includes(phase)
        assert(samples.every(r => +r[6] === (active && stage==='After' ? 1 : 0)))
        if (prefix==='full-' && active && stage==='After')
          assert(samples.every(r => +r[2]===+stats[0][2]+1 && +r[4]===+stats[0][4]+1))
      }
      for(const file of ['series.csv','stats.csv'])
        copyFileSync(join(source,prefix+file),join(folder,prefix+file))
    }
    return new Map(frames.map(row=>[row[0], row]))
  })
  const [w,h] = aspect === '20x9' ? [152,112] : [204,150]
  for (const [j,episode] of episodes.entries()) {
    // Одинаковое окно на всех фазах. В кадре остаются и башня, и цель.
    const all = data.flatMap(m=>phases.map(phase=>m.get(episode+'-'+phase)))
    const tall = episode === 'mixed' || episode === 'volley'
    const [width,height] = aspect === '20x9' ? [340,tall?344:232] : [456,tall?462:312]
    const origin = (axis,size) => {
      const values = all.flatMap(row=>[+row[axis],+row[axis+3]])
      return Math.round((Math.min(...values)+Math.max(...values)-size)/2)
    }
    const overview = 'crop='+[width,height,origin(4,width),origin(5,height)].join(':')
    for (const [k,phase] of phases.entries()) {
      const key = episode+'-'+phase
      const [before,after] = data.map(m=>m.get(key))
      const state = r => r.filter((_,i)=>![4,5,10].includes(i))
      assert.deepEqual(state(before),state(after),key)
      if (k===0) assert.deepEqual(before,after)
      if (k===3) {
        // Контакт взят из вершин меша, затухание из позиции слота. Округление float до 4 знаков.
        const impact = data[1].get(episode+'-impact')
        assert(Math.hypot(after[4]-impact[4], after[5]-impact[5]) < .001, key)
      }
      if (k===2) {
        assert.equal(after[9],['lethal','lost'].includes(episode)?'False':'True')
        if (episode === 'solo' || /^L[123]$/.test(episode)) assert.equal(+after[6], 1)
        assert(+after[10] < 1 && Math.hypot(after[4]-after[7],after[5]-after[8]) < 1)
        impacts.push([aspect,episode,after[1],after[3],after[9],before[10],after[10]].join(','))
      }
      const left = Math.round((+before[4]+ +after[4])/2 - w/2)
      const top = Math.round((+before[5]+ +after[5])/2 - h/2)
      for (const [i,stage] of stages.entries()) {
        const input = join(dir,stage,aspect,key+'.png')
        const bytes = readFileSync(input)
        assert.equal(bytes.readUInt32BE(16),1600)
        assert.equal(bytes.readUInt32BE(20),aspect==='20x9'?720:1000)
        copyFileSync(input,join(dest,stage,key+'.png'))
        const crop = 'crop='+[w,h,left,top].join(':')
        run(['-i',input,'-vf',overview,join(crops,(4*i+k)+'.png')])
        if (phase === 'flight' && /^L[123]$/.test(episode)) {
          const index = i*3 + Number(episode[1]) - 1
          run(['-i',input,'-vf',overview,join(crops,'level'+index+'.png')])
        }
        if (phase !== 'impact') continue
        // Отметки ставятся после увеличения, без изменения исходных кадров или сцены.
        const row = i===0 ? before : after
        const x = n => Math.round((+row[n]-left)*3)
        const y = n => Math.round((+row[n]-top)*3)
        const box = (a,b,w,h,c,t) => 'drawbox='+[a,b,w,h,c,t].join(':')
        const overlay = [crop,'scale=iw*3:ih*3:flags=neighbor','format=rgb24',
          box(x(7)-21,y(8)-21,43,43,'0x071723',5),box(x(7)-20,y(8)-20,41,41,'0x40f9ff',3),
          box(x(4)-13,y(5)-3,27,7,'0x19061c','fill'),box(x(4)-3,y(5)-13,7,27,'0x19061c','fill'),
          box(x(4)-12,y(5)-1,25,3,'0xff4389','fill'),box(x(4)-1,y(5)-12,3,25,'0xff4389','fill')]
        run(['-i',input,'-vf',overlay.join(','),join(crops,'mark'+(2*j+i)+'.png')])
      }
    }
    run(['-i',join(crops,'%d.png'),'-vf','tile=4x2:padding=4:color=#182032','-frames:v','1',join(dest,episode+'.png')])
  }
  run(['-i',join(crops,'level%d.png'),'-vf','tile=3x2:padding=4:color=#182032','-frames:v','1',join(dest,'levels.png')])
  run(['-i',join(crops,'mark%d.png'),'-vf','tile=4x8:padding=5:color=#182032','-frames:v','1',join(dest,'diagnostics.png')])
  for (const speed of [1,2]) {
    const source = join(dir,'After',aspect,'x'+speed)
    const trace = join(source,'combat.csv')
    const rows = csv(trace).slice(1).map(row=>row.map(Number))
    assert.equal(rows.length,240/speed)
    assert(rows.every(([f,tick,rate],i)=>f===i && rate===speed && tick===rows[0][1]+Math.ceil(i*speed/2)))
    assert(rows.some(r=>r[6]>1) && rows.some(r=>r[7]>0) && rows.some(r=>r[6] && r[8]))
    assert(rows.every(r => r[3] > 0 && r[4] >= 0))
    if (speed === 2) {
      const normal = csv(join(dest,'x1.csv')).slice(1).map(row=>row.map(Number))
      for (const [i,row] of rows.entries()) {
        assert.deepEqual(row.slice(3), normal[i*2+1].slice(3))
        assert.equal(row[1], normal[i*2+1][1])
      }
    }
    copyFileSync(trace,join(dest,'x'+speed+'.csv'))
    const movie = join(dest,'x'+speed+'.mp4')
    run(['-framerate','60','-i',join(source,'%04d.jpg'),'-frames:v',String(rows.length),'-c:v','libx264','-preset','fast','-crf','15','-pix_fmt','yuv420p','-movflags','+faststart',movie])
    const [v] = JSON.parse(execFileSync('ffprobe',['-v','error','-count_frames','-show_streams','-of','json',movie])).streams
    assert.deepEqual([v.width,v.height,v.r_frame_rate,+v.nb_read_frames],[1600,aspect==='20x9'?720:1000,'60/1',rows.length])
    videos.push([aspect,speed,v.width,v.height,v.r_frame_rate,v.nb_read_frames].join(','))
  }
}
writeFileSync(join(out,'tests/video.csv'),videos.join('\n')+'\n')
writeFileSync(join(out,'impacts.csv'),impacts.join('\n')+'\n')
