// Walks the stairs of the library up and down with both bodies: alone, chained with the other one behind, and chained to somebody who stands still.
import {load} from './scene.mjs';import {World,Body,Chain} from './body.mjs';
const S=load(process.env.SCENE||'Scenes/Castle.unity'),y0=S.rooms['Library'].p.y,D=Math.PI/180;
const solid=S.out.filter(c=>c.active&&!c.trig&&c.type==='box'&&c.path.startsWith('Library/')).map(c=>({...c,p:{...c.p,y:c.p.y-y0}}));
export const world=new World(solid);console.log(solid.length,'solids in the library');
const R=(r,d,y=0)=>({x:r*Math.sin(d*D),y,z:r*Math.cos(d*D)}),On=(w,far,u,y)=>{const a=w*45*D;return{x:u*Math.cos(a)+far*Math.sin(a),y,z:-u*Math.sin(a)+far*Math.cos(a)}};
// The way over the stairs at a distance from the middle.
const way=r=>[R(r,-44),R(r,-37),...Array.from({length:25},(_,i)=>R(r,-36+i*3)),R(r,40),On(1,6.35,-.45,4.7),On(1,7.2,-.45,4.7),On(1,7.2,.9,4.7)];
export function follow(b,pts,run,o={}){let i=0,t=0,still=0,last=b.p;const dt=o.dt||1/60;while(i<pts.length&&t<60){const p=b.p,q=pts[i];if(Math.hypot(q.x-p.x,q.z-p.z)<.18){i++;continue}const l=Math.hypot(q.x-p.x,q.z-p.z);
  if(o.other)o.other(dt);b.move({x:(q.x-p.x)/l,z:(q.z-p.z)/l},run,dt);if(b.chain)b.chain.late(dt);t+=dt;const n=b.p;still=Math.hypot(n.x-last.x,n.z-last.z)<.15*dt?still+dt:0;last=n;if(still>1.5)return{ok:false,at:i,of:pts.length,p:n,t}}return{ok:i>=pts.length,at:i,of:pts.length,p:b.p,t}}
const say=(n,r)=>console.log(r.ok?'ok   ':'STUCK',n,r.t.toFixed(1)+' s',r.ok?'':`at point ${r.at} of ${r.of}: ${Object.values(r.p).map(a=>a.toFixed(2))}, ${Math.hypot(r.p.x,r.p.z).toFixed(2)} m out, ${(Math.atan2(r.p.x,r.p.z)/D).toFixed(1)} degrees`);
if((process.argv[1]||'').endsWith('stairs.mjs')){
for(const kind of ['thin','big'])for(const run of [false,true])for(const r of [5.35,5.6,5.8]){const w=way(r),b=new Body(world,kind,w[0]);say(`${kind} ${run?'runs':'walks'} up at ${r}`,follow(b,w,run));b.place({...w.at(-1),y:4.75});for(let i=0;i<20;i++)b.move({x:0,z:0},false,1/60);say(`${kind} ${run?'runs':'walks'} down at ${r}`,follow(b,[...w].reverse(),run));b.c.release()}
}
