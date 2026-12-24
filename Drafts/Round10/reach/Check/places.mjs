// Where can both bodies come in a room, and can they always get back? node places.mjs "Library" thin [Scenes/Castle.unity]
// From the first way in: eight ways, on foot and with a jump, from every place that is reached. A place that leads nowhere back is a trap.
import fs from 'fs';import {load} from './scene.mjs';import {World,Body} from './body.mjs';
const [,,room,kind,scene='Scenes/Castle.unity']=process.argv,S=load(scene),at=S.rooms[room].p,rq=S.rooms[room].q;
const solid=S.out.filter(c=>c.active&&!c.trig&&c.type==='box'&&(c.path.startsWith(room+'/'))&&!/\/Leaf( [LR])?$/.test(c.path)).map(c=>({...c,p:{x:c.p.x-at.x,y:c.p.y-at.y,z:c.p.z-at.z}}));
// CASE=97.5: the secret case of the library at that angle, as Books opens it.
if(process.env.CASE){const c=solid.find(s=>s.name==='Secret case'),yaw=(a,x,y,z)=>{a*=Math.PI/180;return{x:x*Math.cos(a)+z*Math.sin(a),y,z:-x*Math.sin(a)+z*Math.cos(a)}},t=45+ +process.env.CASE,h=yaw(225,-1.75,0,8.05),m=yaw(t,-1.14,2.05,-.215);console.log('case was at',c.p,'half',c.half);c.p={x:h.x+m.x,y:m.y,z:h.z+m.z};c.q={x:0,y:Math.sin(t*Math.PI/360),z:0,w:Math.cos(t*Math.PI/360)};console.log('case is at',c.p)}
const w=new World(solid),b=new Body(w,kind,{x:0,y:30,z:0}),CELL=.3,key=p=>`${Math.round(p.x/CELL)},${Math.round(p.y/.25)},${Math.round(p.z/CELL)}`;
const settle=n=>{for(let i=0;i<n;i++)b.move({x:0,z:0},false,1/40)};
const at0=(p,dirx,dirz,jump)=>{b.place(p);b.ground=true;b.fall=0;if(jump){b.fall=-Math.sqrt(2*9.81*1.15*.62);b.ground=false}
  for(let i=0;i<(jump?44:10);i++){b.move({x:dirx,z:dirz},false,1/40);if(jump&&b.ground&&i>12)break}
  for(let i=0;i<60&&(!b.ground||i<8);i++)b.move({x:0,z:0},false,1/40);return b.p};
const ports=Object.entries(S.spots).filter(([k])=>(room==='Hall'?/^Hall\/(Upper)?(Left|Right)$/:new RegExp('^'+room+'/Ports/[^/]+$')).test(k)).map(([k,v])=>({name:k.split('/').pop(),p:v.p,q:v.q})).filter(p=>true);
import {rot} from './scene.mjs';
const inside=ports.map(p=>{const f=rot(p.q,{x:0,y:0,z:-1.7});return{name:p.name,p:{x:p.p.x-at.x+f.x,y:p.p.y-at.y+.1,z:p.p.z-at.z+f.z}}});
// Past the plane of a way in the next room begins.
const outside=p=>ports.some(o=>{const v={x:p.x+at.x-o.p.x,y:0,z:p.z+at.z-o.p.z},f=rot(o.q,{x:0,y:0,z:1});return v.x*f.x+v.z*f.z>-.15&&Math.abs(v.x*f.z-v.z*f.x)<3.2&&p.y+at.y-o.p.y<2.5});
const nodes=new Map(),queue=[];const add=p=>{const k=key(p);if(!nodes.has(k)){nodes.set(k,{p,to:new Set(),walk:false});queue.push(k)}return k};
b.place(inside[0].p);settle(30);const start=add(b.p);
const lowest=Math.min(...solid.filter(s=>/floor|step|basin|bath/i.test(s.name)).map(s=>s.p.y-s.half.y),-.3)-1;
for(let i=0;i<queue.length&&i<30000;i++){const n=nodes.get(queue[i]);for(const jump of [false,true])for(let k=0;k<8;k++){const a=k*Math.PI/4,p=at0(n.p,Math.sin(a),Math.cos(a),jump);if(p.y<lowest||!Number.isFinite(p.x))continue;if(outside(p))continue;n.to.add(add(p))}}
const back=new Map();for(const[k,n]of nodes)for(const t of n.to){if(!back.has(t))back.set(t,[]);back.get(t).push(k)}
const home=new Set([start]),q=[start];while(q.length)for(const k of back.get(q.pop())||[])if(!home.has(k))home.add(k),q.push(k);
const traps=[...nodes].filter(([k])=>!home.has(k)).map(([,n])=>n.p);
const doors=inside.map(d=>d.name+':'+([...nodes.values()].some(n=>Math.hypot(n.p.x-d.p.x,n.p.z-d.p.z)<.6&&Math.abs(n.p.y-d.p.y)<.5)?'ok':'NOT REACHED')).join(' ');
const groups=[];for(const t of traps){const g=groups.find(g=>g.some(o=>Math.hypot(o.x-t.x,o.y-t.y,o.z-t.z)<.7));g?g.push(t):groups.push([t])}
if(process.env.CASE)console.log('in the nook',[...nodes.values()].filter(n=>(n.p.x+n.p.z)*-Math.SQRT1_2>9.2).length);
console.log(`${room}, ${kind}: ${nodes.size} places, highest ${Math.max(...[...nodes.values()].map(n=>n.p.y)).toFixed(2)}, doors ${doors}, ${traps.length} without a way back`+groups.map(g=>`\n   trap ${Object.values(g[0]).map(a=>a.toFixed(2)).join(' ')} (${g.length})`).join(''));
if(process.env.OUT)fs.writeFileSync(`${process.env.OUT}/${process.env.CASE?'open ':''}${scene.split('/').pop()} ${room} ${kind}.json`,JSON.stringify([...nodes.values()].map(n=>Object.values(n.p).map(a=>+a.toFixed(3)))));
