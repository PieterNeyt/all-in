import fs from 'fs'
import {track,cycles,Leg,Arm,smooth} from './cycles.mjs'
import {load,sub,add,mul,dot,cross,len,norm,mid} from './bvh.mjs'
const D=180/Math.PI,N=16,Up=[0,1,0]
const base=(o,i)=>{const z=o.fwd[i];return [cross(Up,z),Up,z]}
const loc=(b,v)=>[dot(b[0],v),dot(b[1],v),dot(b[2],v)]
// Side, up and ahead of the hips, turn of the body, both hands and elbows from the shoulder, and the head.
function row(o,i,at){
 const x=o.f[i],b=base(o,i),h=o.hips[i],up=norm(sub(x.Neck,h)),ra=sub(x.RightArm,x.LeftArm),r=norm(sub(ra,mul(up,dot(ra,up)))),t=[r,up,cross(r,up)]
 const L=t.map(v=>loc(b,v)),d=loc(b,sub(h,at))
 const out=[d[0]/Leg,(h[1]-.8586)/Leg,d[2]/Leg,-Math.asin(L[2][1])*D,Math.atan2(L[2][0],L[2][2])*D,Math.atan2(L[0][1],L[1][1])*D]
 for(const s of ['Left','Right']){const a=x[s+'Arm'],e=sub(x[s+'ForeArm'],a),w=sub(x[s+'Hand'],a),u=norm(w),q=sub(e,mul(u,dot(e,u)));out.push(...loc(t,w).map(v=>v/Arm),...loc(t,q).map(v=>v/Arm))}
 const hd=loc(b,x.turn);out.push(Math.atan2(hd[0],hd[2])*D,Math.asin(hd[1])*D)
 return out}
const lerp=(a,b,t)=>a.map((v,i)=>v+(b[i]-v)*t)
export function gait(name,count,pick){
 const o=track(name);let c=cycles(o).filter(c=>c.turn<32&&c.steady<.4&&Math.abs(c.half-.5)<.13&&c.T>25&&c.T<130)
 const med=k=>{const x=c.map(k).sort((a,b)=>a-b);return x[x.length>>1]}
 const T=med(c=>c.T),v=med(c=>c.v)
 // The straightest ones closest to how he mostly goes.
 const score=c=>c.turn/20+Math.abs(c.T-T)/T*2+Math.abs(c.v-v)/v*2+c.steady*2+Math.abs(c.half-.5)*6-(pick?pick(o,c):0)
 let best=c.map(q=>({q,s:score(q)})).sort((a,b)=>a.s-b.s).map(q=>q.q)
 const take=(q,s)=>{ // s in samples, may be before its start
  const p=s/N,A=q.a.up,H=q.r.up,B=q.b.up,at=p<.5?A+(H-A)*p*2:H+(B-H)*(p*2-1),i=Math.floor(at),k=Math.max(0,Math.min(o.n-2,i));return lerp(row(o,k,o.path[k]),row(o,k+1,o.path[k+1]),at-i)}
 // Out of the best ones a ring of cycles that go over into each other with the least jump.
 const off=(a,b)=>{let d=0;for(const s of [-4,-2,0,2]){const x=take(a,N+s),y=take(b,s);for(const k of [6,7,8,12,13,14])d+=(x[k]-y[k])**2;for(const k of [3,4,5])d+=((x[k]-y[k])/40)**2}return d}
 const pool=best.slice(0,Math.min(best.length,count*2+2)).filter(q=>q.a.up>20&&q.b.up<o.n-40),far=pool.map(a=>pool.map(b=>off(a,b)))
 let ring=null,least=1e9;const go=(r,c)=>{if(c>=least)return;if(r.length==count){const e=c+far[r[count-1]][r[0]];if(e<least)(least=e,ring=[...r]);return}for(let i=0;i<pool.length;i++)if(!r.includes(i))go([...r,i],c+far[r[r.length-1]][i])}
 pool.forEach((_,i)=>go([i],0));best=ring.map(i=>pool[i])
 const rows=[],soft=7
 best.forEach((q,k)=>{const next=best[(k+1)%best.length];for(let s=0;s<N;s++){let r=take(q,s);const w=(s-(N-soft))/soft;if(w>0)r=lerp(r,take(next,s-N),w*w*(3-2*w));rows.push(r)}})
 // The middle of the way is the middle of the clip.
 for(const ch of [0,2]){const m=rows.reduce((a,r)=>a+r[ch],0)/rows.length;rows.forEach(r=>r[ch]-=m)}
 const S=9,foot=Array.from({length:S},()=>[0,0,0]);let cnt=0
 for(const q of best)for(const [s,u] of [[0,q.a],[1,q.r]]){const g=o.foot[s],from=g.t[u.up],to=g.t[u.down],w=sub(to,from),d=Math.hypot(w[0],w[2]);if(d<.2)continue;cnt++
  const pitch=i=>{const a=sub(g.t[i],g.a[i]);return -Math.atan2(a[1],Math.hypot(a[0],a[2]))*D},m=(u.down+Math.round((q.T/2-(u.down-u.up)/1)*.5)),flat=PITCH
  for(let k=0;k<S;k++){const x=u.up+(u.down-u.up)*k/(S-1),i=Math.min(o.n-2,Math.floor(x)),t=x-i,p=lerp(g.t[i],g.t[i+1],t),e=sub(p,from);foot[k][0]+=(e[0]*w[0]+e[2]*w[2])/d/d;foot[k][1]+=(e[1]-w[1]*k/(S-1))/Leg;foot[k][2]+=pitch(i)*(1-t)+pitch(i+1)*t-flat}}
 foot.forEach(r=>{for(let k=0;k<3;k++)r[k]/=cnt})
 const quick=v/Math.sqrt(9.81*Leg),step=v*T/120/Leg
 let sharp=0;rows.forEach((r,i)=>{const a=rows[(i+rows.length-1)%rows.length],b=rows[(i+1)%rows.length];for(const k of [6,7,8,12,13,14])sharp=Math.max(sharp,Math.abs(a[k]+b[k]-2*r[k]))});console.log(name,'sharpest',sharp.toFixed(2))
 return {name,rows,foot,quick,step,share:med(c=>c.share),count:best.length,all:c.length}}
const PITCH=(()=>{const f=load('style/Neutral_ID.bvh'),a=f.slice(300,900).flatMap(x=>['Left','Right'].map(s=>{const d=sub(x[s+'ToeBase'],x[s+'Foot']);return -Math.atan2(d[1],Math.hypot(d[0],d[2]))*D})).sort((a,b)=>a-b);return a[a.length>>1]})()
export function idle(name,seconds,hz=8){
 const o=track(name,true),n=o.n,g=o.foot,bad=i=>g[0].sp[i]>.25||g[1].sp[i]>.25||g[0].t[i][1]>.09||g[1].t[i][1]>.09?1:0
 const W=(seconds+1)*60;let best=-1,least=1e9,sum=0;const lo=240,hi=n-240
 for(let i=lo;i<hi;i++){sum+=bad(i);if(i-lo>=W)sum-=bad(i-W);if(i-lo>=W){const a=i-W,d=len(sub(o.hips[a],o.hips[a+seconds*60]))*30;if(sum+d<least)(least=sum+d,best=a)}}
 const at=i=>mid(o.foot[0].t[i],o.foot[1].t[i]),rows=[]
 const read=x=>{const i=Math.floor(x),a=at(i);return row(o,i,[a[0],0,a[2]])}
 for(let s=0;s<seconds*hz;s++){let r=read(best+s*60/hz);const left=seconds-s/hz;if(left<1){const w=1-left;r=lerp(r,read(Math.max(0,best-left*60)),w*w*(3-2*w))}rows.push(r)}
 for(const ch of [0,2]){const m=rows.reduce((a,r)=>a+r[ch],0)/rows.length;rows.forEach(r=>r[ch]-=m)}
 return {name,rows,moved:least}}
export const Names='side up ahead pitch yaw roll Lx Ly Lz Lex Ley Lez Rx Ry Rz Rex Rey Rez hyaw hpitch'.split(' ')
export const say=c=>{const m=k=>{const x=c.rows.map(r=>r[k]);return Names[k]+' '+Math.min(...x).toFixed(2)+'..'+Math.max(...x).toFixed(2)};console.log(c.name,c.quick?`quick ${c.quick.toFixed(2)} step ${c.step.toFixed(2)} k ${(c.step/(1.1*c.quick**.45)).toFixed(2)} share ${c.share.toFixed(2)} of ${c.all}`:'moved '+c.moved.toFixed(0),'|',Names.map((_,k)=>m(k)).join(', '));if(c.foot)console.log('   foot',c.foot.map(r=>r.map(v=>v.toFixed(2)).join('/')).join(' '))}
if(process.argv[2]=='say')for(const s of process.argv.slice(3))say(s.endsWith('ID')?idle(s,12):gait(s,5))
