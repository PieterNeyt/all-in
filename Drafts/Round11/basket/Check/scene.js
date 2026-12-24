// Reads the real meshes, prefabs and scene (text YAML) of Assets. World points of every drawn mesh.
const fs=require('fs'),path=require('path');
const root=path.resolve(__dirname,'../../../..'),A=root+'/Assets';
const byGuid={};
for(const d of fs.readdirSync(A+'/Models'))if(d.endsWith('.meta')){const t=fs.readFileSync(A+'/Models/'+d,'utf8');byGuid[/guid: (\w+)/.exec(t)[1]]=A+'/Models/'+d.slice(0,-5)}
const docsOf=f=>fs.readFileSync(f,'utf8').replace(/\r/g,'').split(/^--- !u!/m).slice(1).map(t=>{const h=/^(\d+) &(-?\d+)( stripped)?/.exec(t);return{type:+h[1],id:h[2],stripped:!!h[3],t}});
const vec=(t,k)=>{const m=new RegExp(k+': \\{x: ([^,]+), y: ([^,]+), z: ([^,}]+)(?:, w: ([^}]+))?').exec(t);return m&&m.slice(1).filter(x=>x!==undefined).map(Number)};
const ref=(t,k)=>{const m=new RegExp(k+': \\{fileID: (-?\\d+)(?:, guid: (\\w+))?').exec(t);return m&&{id:m[1],guid:m[2]}};
const qmul=(a,b)=>[a[3]*b[0]+a[0]*b[3]+a[1]*b[2]-a[2]*b[1],a[3]*b[1]-a[0]*b[2]+a[1]*b[3]+a[2]*b[0],a[3]*b[2]+a[0]*b[1]-a[1]*b[0]+a[2]*b[3],a[3]*b[3]-a[0]*b[0]-a[1]*b[1]-a[2]*b[2]];
const turn=(q,v)=>{const[x,y,z,w]=q,tx=2*(y*v[2]-z*v[1]),ty=2*(z*v[0]-x*v[2]),tz=2*(x*v[1]-y*v[0]);return[v[0]+w*tx+y*tz-z*ty,v[1]+w*ty+z*tx-x*tz,v[2]+w*tz+x*ty-y*tx]};
const put=(m,v)=>{const r=turn(m.q,[v[0]*m.s[0],v[1]*m.s[1],v[2]*m.s[2]]);return[r[0]+m.p[0],r[1]+m.p[1],r[2]+m.p[2]]};
const join=(a,b)=>({p:put(a,b.p),q:qmul(a.q,b.q),s:a.s.map((x,i)=>x*b.s[i])});
const one={p:[0,0,0],q:[0,0,0,1],s:[1,1,1]};
const files={};
// name -> {points, tris} of one mesh file
function meshes(f){
  if(files[f])return files[f];const out={};
  for(const d of docsOf(f))if(d.type===43){
    const n=+/m_VertexCount: (\d+)/.exec(d.t)[1],data=/_typelessdata: ([0-9a-f]*)/.exec(d.t)[1],size=+/m_DataSize: (\d+)/.exec(d.t)[1];
    const b=Buffer.from(data,'hex'),ch=[...d.t.matchAll(/stream: (\d+)\n\s+offset: (\d+)\n\s+format: (\d+)\n\s+dimension: (\d+)/g)].map(m=>m.slice(1).map(Number));
    if(!n)continue;if(ch[0][2]!==0)throw new Error('format '+f);
    const wide=[4,2,1,1,2,2,1,1,2,2,4,4];let stride=0;for(const[s,o,f2,dim]of ch)if(s===0&&dim&15)stride=Math.max(stride,o+wide[f2]*(dim&15));
    stride=stride+3&~3;if(b.length<n*stride)throw new Error('short '+f+' '+stride);
    const p=[];for(let i=0;i<n;i++)p.push([b.readFloatLE(i*stride),b.readFloatLE(i*stride+4),b.readFloatLE(i*stride+8)]);
    const ib=Buffer.from(/m_IndexBuffer: ([0-9a-f]*)/.exec(d.t)[1],'hex'),big=/m_IndexFormat: 1/.test(d.t),count=+/indexCount: (\d+)/.exec(d.t)[1],tris=[];
    for(let i=0;i<count;i++)tris.push(big?ib.readUInt32LE(i*4):ib.readUInt16LE(i*2));
    out[d.id]={name:/m_Name: (.*)/.exec(d.t)[1],p,tris};
  }
  return files[f]=out;
}
const prefabs={};
function prefab(f){
  if(prefabs[f])return prefabs[f];const go={},tr={},mf=[];
  for(const d of docsOf(f)){
    if(d.type===1)go[d.id]={name:(/m_Name: (.*)/.exec(d.t)||[])[1],on:!/m_IsActive: 0/.test(d.t)};
    if(d.type===4&&!d.stripped)tr[d.id]={go:ref(d.t,'m_GameObject').id,p:vec(d.t,'m_LocalPosition'),q:vec(d.t,'m_LocalRotation'),s:vec(d.t,'m_LocalScale'),up:ref(d.t,'m_Father').id};
    if(d.type===33||d.type===137)mf.push({go:ref(d.t,'m_GameObject').id,mesh:ref(d.t,'m_Mesh')});
  }
  return prefabs[f]={go,tr,mf};
}
// Every mesh of a prefab file: [{name, m, mesh}], change: transform id -> {p,q,s} from a scene
function parts(f,at=one,change={}){
  const P=prefab(f),memo={};
  const own=id=>{const t=P.tr[id],c=change[id]||{};return{p:t.p.map((x,i)=>c['p'+i]??x),q:t.q.map((x,i)=>c['q'+i]??x),s:t.s.map((x,i)=>c['s'+i]??x)}};
  const world=id=>memo[id]??=P.tr[id].up in P.tr?join(world(P.tr[id].up),own(id)):join(at,own(id));
  const shown=id=>(change['go'+P.tr[id].go]??P.go[P.tr[id].go].on)&&(!(P.tr[id].up in P.tr)||shown(P.tr[id].up));
  const res=[];for(const m of P.mf){const id=Object.keys(P.tr).find(i=>P.tr[i].go===m.go);const file=byGuid[m.mesh?.guid];if(!file||!id)continue;const mesh=meshes(file)[m.mesh.id];if(mesh)res.push({name:path.basename(f,'.prefab')+'/'+P.go[m.go].name,m:world(id),mesh,on:shown(id)})}
  res.world=world;return res;
}
function scene(f){
  const docs=docsOf(f),by={};for(const d of docs)by[d.id]=d;
  const inst={};for(const d of docs)if(d.type===1001){
    const change={},src=ref(d.t,'m_SourcePrefab');
    for(const m of d.t.matchAll(/- target: \{fileID: (-?\d+), guid: (\w+), type: \d\}\n\s+propertyPath: (\S+)\n\s+value: ?(.*)/g)){
      const c=/^m_Local(Position|Rotation|Scale)\.(\w)/.exec(m[3]);
      if(c)(change[m[1]]??={})[{Position:'p',Rotation:'q',Scale:'s'}[c[1]]+'xyzw'.indexOf(c[2])]=+m[4];
      if(m[3]==='m_IsActive')change['go'+m[1]]=m[4]==='1';
    }
    inst[d.id]={file:byGuid[src?.guid],up:ref(d.t,'m_TransformParent').id,change};
  }
  const memo={},pm={};
  const placed=i=>pm[i]??=(()=>{const x=inst[i];const at=x.up==='0'?one:world(x.up);return x.file?.endsWith('.prefab')?parts(x.file,at,x.change):Object.assign([],{world:()=>at})})();
  function world(id){return memo[id]??=(()=>{const d=by[id];if(d.stripped){const p=ref(d.t,'m_PrefabInstance').id;return placed(p).world(ref(d.t,'m_CorrespondingSourceObject').id)}
    const own={p:vec(d.t,'m_LocalPosition'),q:vec(d.t,'m_LocalRotation'),s:vec(d.t,'m_LocalScale')},up=ref(d.t,'m_Father').id;return up==='0'?own:join(world(up),own)})()}
  // chain of names, to know in which room something is
  const nameOf=id=>{const d=by[id];if(!d)return'';if(d.stripped)return path.basename(inst[ref(d.t,'m_PrefabInstance').id]?.file||'?','.prefab');const g=by[ref(d.t,'m_GameObject').id];return/m_Name: (.*)/.exec(g.t)?.[1]};
  const chain=id=>{const d=by[id];if(!d||id==='0')return'';const up=d.stripped?inst[ref(d.t,'m_PrefabInstance').id].up:ref(d.t,'m_Father').id;return chain(up)+'/'+nameOf(id)};
  const res=[];for(const i in inst){let L;try{L=placed(i)}catch(e){console.log('skip',inst[i].file,e.message);continue}const c=chain(inst[i].up);for(const x of L)res.push({...x,at:c})}
  // meshes that hang loose in the scene
  for(const d of docs)if(d.type===33&&!d.stripped){const g=ref(d.t,'m_GameObject').id,mr=ref(d.t,'m_Mesh'),file=byGuid[mr?.guid];if(!file)continue;const t=docs.find(x=>x.type===4&&!x.stripped&&ref(x.t,'m_GameObject')?.id===g);if(t&&meshes(file)[mr.id])res.push({name:'loose/'+nameOf(t.id),m:world(t.id),mesh:meshes(file)[mr.id],on:true,at:chain(t.id)})}
  const find=n=>{for(const d of docs)if(d.type===4&&!d.stripped&&nameOf(d.id)===n)return world(d.id)};
  return Object.assign(res,{find,colliders:docs.filter(d=>d.type===65)});
}
module.exports={A,parts,scene,put,turn,join,one,meshes};
