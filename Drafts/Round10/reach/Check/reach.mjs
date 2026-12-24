// Every thing that can be touched, from every place where a body can stand within 2.2 m of it: does looking at it give it, as it is and with the new rule?
// node reach.mjs > things.txt. Needs the places of places.mjs in OUT.
import fs from 'fs';import {load,rot} from './scene.mjs';
const BODIES={thin:{eye:1.76,crouch:.96,high:2.6,r:.22},big:{eye:1.4,crouch:.6,high:2.05,r:.34}};
const D=Math.PI/180,sub=(a,b)=>({x:a.x-b.x,y:a.y-b.y,z:a.z-b.z}),add=(a,b,t=1)=>({x:a.x+b.x*t,y:a.y+b.y*t,z:a.z+b.z*t}),dot=(a,b)=>a.x*b.x+a.y*b.y+a.z*b.z,len=a=>Math.hypot(a.x,a.y,a.z),norm=a=>{const l=len(a)||1;return{x:a.x/l,y:a.y/l,z:a.z/l}};
const inv=(q,v)=>rot({x:-q.x,y:-q.y,z:-q.z,w:q.w},v);
const nearest=(b,p)=>{const l=inv(b.q,sub(p,b.p)),c={x:Math.min(b.half.x,Math.max(-b.half.x,l.x)),y:Math.min(b.half.y,Math.max(-b.half.y,l.y)),z:Math.min(b.half.z,Math.max(-b.half.z,l.z))};return add(b.p,rot(b.q,c))};
function ray(b,o,d,max){const l=inv(b.q,sub(o,b.p)),v=inv(b.q,d);let a=-1e9,z=1e9;for(const k of 'xyz'){if(Math.abs(v[k])<1e-9){if(Math.abs(l[k])>b.half[k])return null;continue}let t0=(-b.half[k]-l[k])/v[k],t1=(b.half[k]-l[k])/v[k];if(t0>t1)[t0,t1]=[t1,t0];a=Math.max(a,t0);z=Math.min(z,t1)}return a<=z&&a>1e-6&&a<=max?a:null}
const first=(all,o,d,max)=>{let best=null,t=max;for(const b of all){const h=ray(b,o,d,t);if(h!==null){t=h;best=b}}return best&&{b:best,t}};
function ball(b,o,d,r,max){let t=0;if(len(sub(nearest(b,o),o))<=r)return null;for(let i=0;i<60&&t<=max;i++){const p=add(o,d,t),n=nearest(b,p),g=len(sub(n,p))-r;if(g<.001)return{t,point:n};t+=g}return null}
// Player.Aim as it is.
function oldAim(all,eye,f,feet,k){
  const h=first(all,eye,f,2.2);if(h&&h.b.use&&(h.b.min-feet)<=k.high)return h.b.use;
  let least=1e9,found=null;for(const b of all){if(!b.use||b.min-feet>k.high)continue;const s=ball(b,eye,f,.3,1.9);if(!s)continue;const w=sub(s.point,eye),l=len(w),e=first(all,eye,norm(w),l-.02);if(e&&e.b.use!==b.use)continue;const off=Math.acos(Math.min(1,dot(norm(w),f)))/D;if(off<least){least=off;found=b.use}}return found}
// TouchRules and Player.Aim with the blocks.
export const RULE={Far:2.2,Below:.7,Above:3,Wide:25,UpDown:.8,Lies:.15};
function newAim(all,eye,f,feet,k,yaw,pitch){
  let least=1e9,found=null;
  for(const b of all){if(!b.use)continue;const most=RULE.Far*.98/Math.max(.05,Math.hypot(f.x,f.z)),fit=v=>Math.max(0,Math.min(most,v));let t=fit(dot(sub(b.p,eye),f)),p;for(let i=0;i<4;i++){p=nearest(b,add(eye,f,t));t=fit(dot(sub(p,eye),f))}
    for(const q of [p,b.p,nearest(b,eye)]){if(!touch(q,eye,feet))continue;const off=offOf(q,eye,f,yaw,pitch);if(off>RULE.Wide||off>=least)continue;if(!sees(all,b,eye,q))continue;least=off;found=b.use;break}}
  return found}
const touch=(q,eye,feet)=>Math.hypot(q.x-eye.x,q.z-eye.z)<=RULE.Far&&q.y-feet<=RULE.Above&&q.y-feet>=-RULE.Below;
function offOf(q,eye,f,yaw,pitch){const w=sub(q,eye),x=w.x*Math.cos(yaw)-w.z*Math.sin(yaw),z0=w.x*Math.sin(yaw)+w.z*Math.cos(yaw),y=w.y*Math.cos(pitch)-z0*Math.sin(pitch),z=w.y*Math.sin(pitch)+z0*Math.cos(pitch);if(z<=0)return 1e9;const l=Math.hypot(x,y,z);return Math.hypot(Math.asin(x/l)/D,Math.atan2(y,z)/D*RULE.UpDown)}
function sees(all,b,eye,q){const w=sub(q,eye),l=len(w),d=norm(w);for(const o of all){if(o===b||o.use===b.use)continue;const h=ray(o,eye,d,l);if(h===null)continue;if(o.leaf||len(sub(add(eye,d,h),nearest(b,add(eye,d,h))))>RULE.Lies)return false}return true}
const look=(eye,q)=>{const w=sub(q,eye);return[Math.atan2(w.x,w.z),Math.atan2(w.y,Math.hypot(w.x,w.z))]},ahead=(yaw,p)=>({x:Math.sin(yaw)*Math.cos(p),y:Math.sin(p),z:Math.cos(yaw)*Math.cos(p)});
const TYPES=new Set(['Bell','Door','ShutDoor','Loose','LiftRug','KnockDoor','DinnerThing','Handle','Guestbook']);
export function things(scene,room,pool,o={}){
  const S=load(scene),at=S.rooms[room].p,all=S.out.filter(c=>c.active&&!c.trig&&c.type==='box'&&c.layer!==2).map(c=>{const m=c.monos.find(m=>TYPES.has(m.type)),p=sub(c.p,at),up=[rot(c.q,{x:c.half.x,y:0,z:0}),rot(c.q,{x:0,y:c.half.y,z:0}),rot(c.q,{x:0,y:0,z:c.half.z})].reduce((s,v)=>s+Math.abs(v.y),0);return{...c,p,min:p.y-up,max:p.y+up,leaf:!!m&&(m.type==='Door'||m.type==='ShutDoor'),use:m&&!(o.without&&o.without.test(m.owner||''))?m.b+c.path.replace(/\/Leaf [LR]$/,''):null,title:(m?m.owner||m.type:'')+(m&&Number.isFinite(m.number)?' '+m.number:'')+' '+c.path.split('/').slice(-2).join('/')}}).filter(c=>Math.abs(c.p.y)<40);
  for(const e of o.extra||[])all.push({q:{x:0,y:0,z:0,w:1},...e,min:e.p.y-e.half.y,max:e.p.y+e.half.y,use:e.title});
  const list=all.filter(c=>c.use&&(o.only?o.only(c):true));const rows=[];
  for(const b of list){const row={room,title:b.title,low:b.min,high:b.max};
    for(const kind of ['thin','big']){const k=BODIES[kind],places=JSON.parse(fs.readFileSync(`${process.env.OUT}/${pool} ${kind}.json`)).map(([x,y,z])=>({x,y,z})).filter(p=>{const n=nearest(b,{x:p.x,y:Math.min(b.max,Math.max(b.min,p.y+1)),z:p.z}),d=Math.hypot(n.x-p.x,n.z-p.z);p.d=d;return d<2.1&&b.min-p.y<3&&b.max-p.y>-.7});
      const near=all.filter(c=>len(sub(nearest(c,b.p),b.p))<5);
      const test=(ps,aim,low)=>{let ok=0,share=0;for(const p of ps){const eye={x:p.x,y:p.y+(low?k.crouch:k.eye),z:p.z},[yw,pt]=look(eye,b.p);if(aim(near,eye,ahead(yw,pt),p.y,k,yw,pt)===b.use)ok++;let n=0,h=0;if(!low)for(const a of [-14,-7,7,14])for(const c of [-14,-7,7,14]){n++;const y=yw+a*D,q=pt+c*D;if(aim(near,eye,ahead(y,q),p.y,k,y,q)===b.use)h++}share+=n?h/n:0}return ps.length?[ok/ps.length,share/ps.length]:[NaN,NaN]};
      const pick=(lo,hi)=>{const l=places.filter(p=>p.d>=lo&&p.d<hi&&places.length&&seesAny(near,b,p,k));return l.filter((_,i)=>i%Math.max(1,Math.floor(l.length/12))===0)};
      const nearby=pick(0,.7),usual=pick(.7,1.5);row[kind]={n:nearby.length,u:usual.length,oldNear:test(nearby,oldAim),oldUsual:test(usual,oldAim),oldLow:test(nearby.concat(usual),oldAim,true),newNear:test(nearby,newAim),newUsual:test(usual,newAim)}}
    rows.push(row)}
  return rows}
// Not from behind a wall: something of it is in sight.
function seesAny(all,b,p,k){for(const h of [k.eye,k.crouch]){const eye={x:p.x,y:p.y+h,z:p.z};for(const q of [b.p,nearest(b,eye)])if(sees(all,b,eye,q))return true}return false}
export const pc=v=>Number.isNaN(v)?'  - ':String(Math.round(v*100)).padStart(3)+'%';
export function print(rows){for(const r of rows){const s=k=>{const t=r[k];return`${pc(t.oldNear[0])}${pc(t.oldUsual[0])} (${pc(t.oldUsual[1])}, low ${pc(t.oldLow[0])}) > ${pc(t.newNear[0])}${pc(t.newUsual[0])} (${pc(t.newUsual[1])})`};console.log(`${r.title.slice(0,46).padEnd(46)} ${r.low.toFixed(2).padStart(5)}-${r.high.toFixed(2).padEnd(5)} | thin ${s('thin')} | big ${s('big')}`)}}
const on=(turn,u,y,far)=>{const a=turn*D;return{x:u*Math.cos(a)+far*Math.sin(a),y,z:-u*Math.sin(a)+far*Math.cos(a)}},box=(title,turn,u,y,far,x,yy,z)=>({title,p:on(turn,u,y,far),half:{x:x/2,y:yy/2,z:z/2},q:{x:0,y:Math.sin(turn*D/2),z:0,w:Math.cos(turn*D/2)}});
// What is new in round 10: the books of LibrarySetup and the things of RoomScenery that have another box than before.
export const NEW={Library:[['a',0,1.7,0,3],['b',315,-1.2,0,2],['c',180,.4,4.7,3],['d',270,-1.3,4.7,2]].map(([n,t,u,f,s])=>box('Book '+n,t,u,f+.16+s*.44+.17,7.96,.34,.5,.2)).concat([box('Curio globe',0,3.2,1.05,1.9,1.02,.9,1.02),box('Curio old clock',0,0,5.9,7.93,.72,1.7,.08)]),
  BathHouse:[1.3,2.75,4.2].map(x=>box('Curio mirror',0,x,1.67,-5.44,.5,.6,.03)),'Clock room':[box('Curio listen',-15,0,1.4,6.93,.7,.9,.08)]};
if((process.argv[1]||'').endsWith('reach.mjs')){
  console.log('Looking straight at it, standing: near (to 0.7 m), ordinary (0.7 to 1.5 m), between brackets the same looking 7 to 14 degrees beside it; low is crouched. Before > after.');
  console.log('\n# Hall, first visit');print(things('Scenes/Hall.unity','Hall','Castle.unity Hall',{only:c=>c.p.z<28&&!/Bedroom|corridor/.test(c.path)}));
  for(const r of ['Hall','Bedroom','Arched corridor','Library','Shrinking corridor','BathHouse','Clock room','Portrait gallery','Entrance corridor']){console.log('\n# '+r);print(things('Scenes/Castle.unity',r,'Castle.unity '+r))}
  for(const r in NEW){console.log('\n# Round 10, '+r);print(things('Scenes/Castle.unity',r,'Castle.unity '+r,{without:/Game$/,extra:NEW[r]}))}
  console.log('\n# Dining hall');print(things('Scenes/Dinner.unity','Dining hall','Dinner.unity Dining hall',{only:c=>/^Dining hall|Door of the dining/.test(c.path)}));
}
