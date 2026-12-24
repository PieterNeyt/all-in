// Chained: one stands still somewhere near the foot or the top of the stairs, the other one goes up or down past them. How often does he not get there?
// node apart.mjs [new]: with the block for Chain.
import fs from 'fs';import {world,follow} from './stairs.mjs';import {Body,Chain} from './body.mjs';
const D=Math.PI/180,R=(r,d,y=0)=>({x:r*Math.sin(d*D),y,z:r*Math.cos(d*D)}),On=(w,far,u,y)=>{const a=w*45*D;return{x:u*Math.cos(a)+far*Math.sin(a),y,z:-u*Math.sin(a)+far*Math.cos(a)}};
const up=[R(5.6,-39),...Array.from({length:25},(_,i)=>R(5.6,-36+i*3,(i+.5)*.188)),R(5.6,40,4.75),On(1,6.35,-.45,4.75),On(1,7.2,-.45,4.75),On(1,7.2,2.2,4.75)];
const places=JSON.parse(fs.readFileSync(process.env.OUT+'/Castle.unity Library big.json')).map(([x,y,z])=>({x,y,z}));
for(const lead of ['thin','big'])for(const dir of ['up','down']){
  const w=dir==='up'?up:[...up].reverse(),s=w[0],near=places.filter(p=>Math.abs(p.y-(dir==='up'?0:4.7))<.1&&Math.hypot(p.x-s.x,p.z-s.z)<1.35&&Math.hypot(p.x-s.x,p.z-s.z)>.3);
  let stuck=0,long=0;const where=[];
  for(const p of near){const a=new Body(world,lead,{...s,y:s.y+.05}),b=new Body(world,lead==='thin'?'big':'thin',{...p,y:p.y+.05}),c=new Chain(a,b);c.isNew=process.argv[2]==='new';
    const r=follow(a,w.slice(1),false,{dt:1/40,other:dt=>b.move({x:0,z:0},false,dt)});if(!r.ok){stuck++;where.push(`${(Math.atan2(r.p.x,r.p.z)/D).toFixed(0)} deg/${r.p.y.toFixed(1)} m high`)}else long=Math.max(long,r.t);a.c.release();b.c.release()}
  console.log(`${lead} goes ${dir}: other one still at ${near.length} places, ${stuck} times stuck, longest ${long.toFixed(1)} s`,[...new Set(where)].slice(0,6).join(', '));
}
