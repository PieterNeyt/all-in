// Reads a scene or prefab as Unity saved it: every collider in its place in the world, with what hangs on it. Nothing runs, nothing is changed.
import fs from 'fs';import path from 'path';
export const ROOT=path.resolve(process.env.HOTEL||'C:/Users/neytp/UnityProjects/Hotel');
const guids=new Map();
(function walk(d){for(const e of fs.readdirSync(d,{withFileTypes:true})){const p=d+'/'+e.name;if(e.isDirectory())walk(p);else if(/\.(cs|prefab)\.meta$/.test(e.name)){const m=/guid: (\w+)/.exec(fs.readFileSync(p,'utf8'));if(m)guids.set(m[1],p.slice(0,-5))}}})(ROOT+'/Assets');
const nums=s=>{const o={};for(const m of s.matchAll(/([xyzw]): (-?[\d.e+-]+)/g))o[m[1]]=+m[2];return o};
const V=(b,k,d)=>{const m=new RegExp('^\\s+'+k+': \\{([^}]*)\\}','m').exec(b);return m?nums(m[1]):d};
const N=(b,k,d)=>{const m=new RegExp('^\\s+'+k+': (-?[\\d.e+-]+)\\s*$','m').exec(b);return m?+m[1]:d};
const R=(b,k)=>{const m=new RegExp('^\\s+'+k+': \\{fileID: (-?\\d+)','m').exec(b);return m?m[1]:'0'};
const cache=new Map();
function parse(file){
  if(cache.has(file))return cache.get(file);
  const objs=[];
  for(const part of fs.readFileSync(file,'utf8').replace(/\r/g,'').split(/^--- /m).slice(1)){
    const h=/^!u!(\d+) &(-?\d+)( stripped)?/.exec(part);if(!h)continue;const t=+h[1];
    if(![1,4,224,65,135,136,64,143,114,1001].includes(t))continue;
    objs.push({t,id:h[2],stripped:!!h[3],b:part});
  }
  cache.set(file,objs);return objs;
}
const mix=(a,b)=>((BigInt(a)^BigInt(b))&0x7fffffffffffffffn).toString();
// One copy of everything in the file, by id.
function make(file){
  const all=new Map(),later=[];
  for(const o of parse(file)){
    if(o.stripped)continue;const b=o.b;
    if(o.t===1)all.set(o.id,{k:'go',name:(/m_Name: (.*)/.exec(b)||[])[1]||'',active:N(b,'m_IsActive',1),layer:N(b,'m_Layer',0)});
    else if(o.t===4||o.t===224)all.set(o.id,{k:'tr',go:R(b,'m_GameObject'),up:R(b,'m_Father'),p:V(b,'m_LocalPosition',{x:0,y:0,z:0}),q:V(b,'m_LocalRotation',{x:0,y:0,z:0,w:1}),s:V(b,'m_LocalScale',{x:1,y:1,z:1})});
    else if(o.t===114){const g=/m_Script: .*guid: (\w+)/.exec(b);all.set(o.id,{k:'mono',go:R(b,'m_GameObject'),type:g&&guids.has(g[1])?path.basename(guids.get(g[1]),'.cs'):'?',on:N(b,'m_Enabled',1),b})}
    else if(o.t===1001)later.push(o);
    else all.set(o.id,{k:'col',t:o.t,go:R(b,'m_GameObject'),on:N(b,'m_Enabled',1),trig:N(b,'m_IsTrigger',0),size:V(b,'m_Size'),c:V(b,'m_Center',{x:0,y:0,z:0}),r:N(b,'m_Radius'),h:N(b,'m_Height'),dir:N(b,'m_Direction',1)});
  }
  for(const o of later){
    const src=/m_SourcePrefab: \{fileID: -?\d+, guid: (\w+)/.exec(o.b),f=src&&guids.get(src[1]);if(!f||!f.endsWith('.prefab'))continue;
    const parent=R(o.b,'m_TransformParent'),inner=make(f),fix=id=>id==='0'?'0':mix(o.id,id);
    const gone=new Set([...(/m_RemovedComponents:([\s\S]*?)m_RemovedGameObjects:([\s\S]*?)m_AddedGameObjects/.exec(o.b)||['','',''])[0].matchAll(/fileID: (-?\d+), guid/g)].map(m=>m[1]));
    for(const m of o.b.matchAll(/- target: \{fileID: (-?\d+),[^}]*\}\s+propertyPath: (\S+)\s+value: ?(.*)/g)){
      const x=inner.get(m[1]);if(!x)continue;const a=/^m_Local(Position|Rotation|Scale)\.(\w)/.exec(m[2]);
      if(a&&x.k==='tr')x[{Position:'p',Rotation:'q',Scale:'s'}[a[1]]][a[2]]=+m[3];
      else if(m[2]==='m_Name'&&x.k==='go')x.name=m[3];else if(m[2]==='m_IsActive'&&x.k==='go')x.active=+m[3];else if(m[2]==='m_Enabled')x.on=+m[3];
    }
    for(const [id,x] of inner){if(gone.has(id))continue;const y={...x,p:x.p&&{...x.p},q:x.q&&{...x.q},s:x.s&&{...x.s}};if(y.go)y.go=fix(y.go);if(y.k==='tr')y.up=y.up==='0'?parent:fix(y.up);all.set(fix(id),y)}
  }
  // Stripped ones are the same things under the name that this file gives them.
  for(const o of parse(file))if(o.stripped){const s=/m_CorrespondingSourceObject: \{fileID: (-?\d+)/.exec(o.b),i=R(o.b,'m_PrefabInstance');if(s&&i!=='0'){const x=all.get(mix(i,s[1]));if(x&&!all.has(o.id))all.set(o.id,{k:'same',as:mix(i,s[1])})}}
  const real=id=>{const x=all.get(id);return x&&x.k==='same'?x.as:id};
  for(const x of all.values()){if(x.go)x.go=real(x.go);if(x.up)x.up=real(x.up)}
  for(const [id,x] of [...all])if(x.k==='same')all.delete(id),all.set(id,x);
  return all;
}
export const rot=(q,v)=>{const{x,y,z,w}=q,tx=2*(y*v.z-z*v.y),ty=2*(z*v.x-x*v.z),tz=2*(x*v.y-y*v.x);return{x:v.x+w*tx+y*tz-z*ty,y:v.y+w*ty+z*tx-x*tz,z:v.z+w*tz+x*ty-y*tx}};
const mul=(a,b)=>({x:a.w*b.x+a.x*b.w+a.y*b.z-a.z*b.y,y:a.w*b.y+a.y*b.w+a.z*b.x-a.x*b.z,z:a.w*b.z+a.z*b.w+a.x*b.y-a.y*b.x,w:a.w*b.w-a.x*b.x-a.y*b.y-a.z*b.z});
export const load=name=>{
  const all=make(ROOT+'/Assets/'+name),trOf=new Map(),monos=new Map();
  for(const [id,x] of all){if(x.k==='tr')trOf.set(x.go,id);if(x.k==='mono'){if(!monos.has(x.go))monos.set(x.go,[]);monos.get(x.go).push(x)}}
  const seen=new Map();
  const world=id=>{if(seen.has(id))return seen.get(id);const t=all.get(id),g=all.get(t.go);let w;
    if(t.up==='0'||!all.get(t.up))w={p:t.p,q:t.q,s:t.s,active:g?!!g.active:true,path:g?g.name:'?',chain:[t.go]};
    else{const u=world(t.up),v=rot(u.q,{x:t.p.x*u.s.x,y:t.p.y*u.s.y,z:t.p.z*u.s.z});w={p:{x:u.p.x+v.x,y:u.p.y+v.y,z:u.p.z+v.z},q:mul(u.q,t.q),s:{x:u.s.x*t.s.x,y:u.s.y*t.s.y,z:u.s.z*t.s.z},active:u.active&&(!g||!!g.active),path:u.path+'/'+(g?g.name:'?'),chain:[t.go,...u.chain]}}
    seen.set(id,w);return w};
  const out=[];
  for(const x of all.values())if(x.k==='col'){const id=trOf.get(x.go);if(!id)continue;const w=world(id),g=all.get(x.go);
    const c=rot(w.q,{x:x.c.x*w.s.x,y:x.c.y*w.s.y,z:x.c.z*w.s.z});
    out.push({name:g.name,path:w.path,layer:g.layer,active:w.active&&!!x.on,trig:!!x.trig,type:{65:'box',135:'sphere',136:'capsule',64:'mesh',143:'body'}[x.t],p:{x:w.p.x+c.x,y:w.p.y+c.y,z:w.p.z+c.z},q:w.q,half:x.size&&{x:Math.abs(x.size.x*w.s.x)/2,y:Math.abs(x.size.y*w.s.y)/2,z:Math.abs(x.size.z*w.s.z)/2},r:x.r,h:x.h,
      monos:w.chain.flatMap((go,depth)=>(monos.get(go)||[]).map(m=>({type:m.type,depth,number:N(m.b,'Number'),owner:(all.get(R(m.b,'Owner'))||{}).type,b:m.b})))});}
  const rooms={};for(const x of all.values())if(x.k==='mono'&&x.type==='Room'){const w=world(trOf.get(x.go));rooms[w.path]={p:w.p,q:w.q}}
  const spots={};for(const[id,x]of all)if(x.k==='tr')spots[world(id).path]=world(id);
  return{out,rooms,spots,all};
};
