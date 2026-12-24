// Both on the stairs with the chain on: the leader walks, the other one (a player that stands still, or one that follows) hangs on it.
import {world,follow} from './stairs.mjs';import {Body,Chain} from './body.mjs';
const D=Math.PI/180,R=(r,d,y=0)=>({x:r*Math.sin(d*D),y,z:r*Math.cos(d*D)}),On=(w,far,u,y)=>{const a=w*45*D;return{x:u*Math.cos(a)+far*Math.sin(a),y,z:-u*Math.sin(a)+far*Math.cos(a)}};
const way=r=>[R(r,-44),R(r,-37),...Array.from({length:25},(_,i)=>R(r,-36+i*3,(i+.5)*.188)),R(r,40,4.75),On(1,6.35,-.45,4.75),On(1,7.2,-.45,4.75),On(1,7.2,.9,4.75),On(1,7.2,2.2,4.75)];
const say=(n,r,c)=>console.log(r.ok?'ok   ':'STUCK',n,r.t.toFixed(1)+' s',r.ok?'':`${(Math.hypot(r.p.x,r.p.z)).toFixed(2)} out, ${(Math.atan2(r.p.x,r.p.z)/D).toFixed(1)} deg, high ${r.p.y.toFixed(2)}`,'furthest apart',c.max.toFixed(2),'loose',c.loose.toFixed(2));
// As Partner does it: crumb by crumb, at the speed of the other one.
function partner(me,him){const trail=[];let going=false;return dt=>{const a=him.p,m=me.p;if(!trail.length||Math.hypot(trail.at(-1).x-a.x,trail.at(-1).z-a.z)>.25)trail.push(a);while(trail.length>1&&Math.hypot(trail[0].x-m.x,trail[0].z-m.z)<.2)trail.shift();
  let gap=Math.hypot(trail[0].x-m.x,trail[0].z-m.z);for(let i=1;i<trail.length;i++)gap+=Math.hypot(trail[i].x-trail[i-1].x,trail[i].z-trail[i-1].z);going=gap>(going?1:1.1);const l=Math.hypot(trail[0].x-m.x,trail[0].z-m.z)||1;const v=Math.min(4.3,Math.max(.5,Math.hypot(him.speed.x,him.speed.z)+(gap-1)*3))/2.3;me.move(going?{x:(trail[0].x-m.x)/l*v,z:(trail[0].z-m.z)/l*v}:{x:0,z:0},false,dt)}}
for(const lead of ['thin','big'])for(const run of [false,true])for(const up of [true,false])for(const mode of ['computer','stands','idle at the side']){
  const w=up?way(5.6):[...way(5.6)].reverse(),a=new Body(world,lead,{...w[1],y:w[1].y+.05}),o=lead==='thin'?'big':'thin',start=mode==='idle at the side'?(up?R(4.4,-37,.05):On(1,7.2,1.4,4.8)):{...w[0],y:w[0].y+.05},b=new Body(world,o,start),c=new Chain(a,b);
  const step=mode==='computer'?partner(b,a):dt=>b.move({x:0,z:0},false,dt);
  say(`${lead} ${run?'runs':'walks'} ${up?'up':'down'}, ${o} ${mode}`,follow(a,w.slice(2),run,{other:step}),c);a.c.release();b.c.release();
}
