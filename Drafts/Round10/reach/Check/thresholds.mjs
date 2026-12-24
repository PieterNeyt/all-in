// Over the threshold from every room into every other one, joined as Moving.Join does: walking and running, both bodies, in the middle and near the jambs. The door leaves are open.
import {load,rot} from './scene.mjs';import {World,Body,BODIES} from './body.mjs';
const S=load('Scenes/Castle.unity'),yawOf=q=>2*Math.atan2(q.y,q.w),turn=(a,v)=>({x:v.x*Math.cos(a)+v.z*Math.sin(a),y:v.y,z:-v.x*Math.sin(a)+v.z*Math.cos(a)}),mul=(a,b)=>({x:a.w*b.x+a.x*b.w+a.y*b.z-a.z*b.y,y:a.w*b.y-a.x*b.z+a.y*b.w+a.z*b.x,z:a.w*b.z+a.x*b.y-a.y*b.x+a.z*b.w,w:a.w*b.w-a.x*b.x-a.y*b.y-a.z*b.z});
const names=['Hall','Bedroom','Arched corridor','Library','Shrinking corridor','BathHouse','Clock room','Portrait gallery','Entrance corridor','Dining hall'];
const boxes=r=>S.out.filter(c=>c.active&&!c.trig&&c.type==='box'&&c.path.startsWith(r+'/')&&!/\/Leaf( [LR])?$/.test(c.path));
const ports=names.flatMap(r=>Object.entries(S.spots).filter(([k])=>(r==='Hall'?/^Hall\/(Upper)?(Left|Right)$/:new RegExp('^'+r+'/Ports/[^/]+$')).test(k)).map(([k,v])=>({r,name:k.split('/').pop(),p:v.p,a:yawOf(v.q)})));
// The port to the middle of the world, with its forward along z (or against it for the second room).
const lay=(o,back)=>{const a=(back?Math.PI:0)-o.a,q={x:0,y:Math.sin(a/2),z:0,w:Math.cos(a/2)};return boxes(o.r).filter(c=>Math.hypot(c.p.x-o.p.x,c.p.z-o.p.z)-Math.hypot(c.half.x,c.half.z)<5).map(c=>({...c,p:turn(a,{x:c.p.x-o.p.x,y:c.p.y-o.p.y,z:c.p.z-o.p.z}),q:mul(q,c.q)}))};
let n=0;const bad={};
for(const a of ports)for(const b of ports){if(a.r===b.r)continue;const w=new World([...lay(a,false),...lay(b,true)]);
  for(const kind of ['thin','big'])for(const run of [false,true])for(const side of [-.5,0,.5]){const o=new Body(w,kind,{x:side,y:.08,z:-1.3});let low=0;for(let i=0;i<20;i++)o.move({x:0,z:0},false,1/60);
    for(let i=0;i<240&&o.p.z<1.3;i++){o.move({x:0,z:1},run,1/60);low=Math.min(low,o.p.y)}n++;
    if(o.p.z<1.3||low<-.5){const k=`${a.r}/${a.name} > ${b.r}/${b.name}`;(bad[k]??=[]).push(`${kind}${run?' runs':''} ${side}: z ${o.p.z.toFixed(2)} y ${o.p.y.toFixed(2)}`)}}}
console.log(`${ports.length} ways in, ${n} crossings, ${Object.keys(bad).length} pairs with a failure`);
for(const[k,v]of Object.entries(bad).slice(0,25))console.log(k,'|',v.slice(0,3).join('; '),v.length);
