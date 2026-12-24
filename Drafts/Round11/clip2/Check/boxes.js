// Every BoxCollider of Night.unity, prefabs included: {chain,name,on,trigger,layer,p,q,half}
const S=require('../../basket/Check/scene.js'),fs=require('fs'),path=require('path');
const {A,join,put,turn,one}=S;
const byGuid={};
(function walk(d){for(const e of fs.readdirSync(d,{withFileTypes:true})){const f=d+'/'+e.name;if(e.isDirectory())walk(f);else if(/\.(prefab|cs)\.meta$/.test(e.name))byGuid[/guid: (\w+)/.exec(fs.readFileSync(f,'utf8'))[1]]=f.slice(0,-5)}})(A);
const docsOf=f=>fs.readFileSync(f,'utf8').replace(/\r/g,'').split(/^--- !u!/m).slice(1).map(t=>{const h=/^(\d+) &(-?\d+)( stripped)?/.exec(t);return{type:+h[1],id:h[2],stripped:!!h[3],t}});
const vec=(t,k)=>{const m=new RegExp(k+': \\{x: ([^,]+), y: ([^,]+), z: ([^,}]+)(?:, w: ([^}]+))?').exec(t);return m&&m.slice(1).filter(x=>x!==undefined).map(Number)};
const ref=(t,k)=>{const m=new RegExp(k+': \\{fileID: (-?\\d+)(?:, guid: (\\w+))?').exec(t);return m&&{id:m[1],guid:m[2]}};
const cache={};
function load(f){return cache[f]??=(()=>{const L=docsOf(f),by={},trOf={},comps={};for(const d of L)by[d.id]=d;
 for(const d of L)if((d.type===4||d.type===224)&&!d.stripped)trOf[ref(d.t,'m_GameObject').id]=d.id;
 return{f,L,by,trOf}})()}
// instance of a file: change maps
function open(f,at,change={},base='',baseOn=true,removed=new Set()){
 const F=load(f),memo={},inst={},res=[];
 for(const d of F.L)if(d.type===1001){const ch={},src=ref(d.t,'m_SourcePrefab'),gone=new Set();
  for(const m of d.t.matchAll(/- target: \{fileID: (-?\d+), guid: (\w+), type: \d\}\n\s+propertyPath: (\S+)\n\s+value: ?(.*)/g))((ch[m[1]]??={})[m[3]]=m[4]);
  const r=/m_RemovedComponents:([\s\S]*?)m_AddedGameObjects/.exec(d.t);if(r)for(const m of r[1].matchAll(/fileID: (-?\d+)/g))gone.add(m[1]);
  inst[d.id]={file:byGuid[src?.guid],up:ref(d.t,'m_TransformParent').id,ch,gone}}
 const placed={};
 const placedOf=i=>placed[i]??=(()=>{const x=inst[i],u=x.up==='0'?{m:at,c:base,on:baseOn}:info(x.up);return x.file?.endsWith('.prefab')?open(x.file,u.m,x.ch,u.c,u.on,x.gone):null})();
 function info(id){return memo[id]??=(()=>{const d=F.by[id];
  if(!d)return{m:at,c:base+'/?',on:baseOn};
  if(d.stripped){const p=placedOf(ref(d.t,'m_PrefabInstance').id);return p?p.info(ref(d.t,'m_CorrespondingSourceObject').id):{m:at,c:base+'/??',on:baseOn}}
  const c=change[id]||{},g=F.by[ref(d.t,'m_GameObject').id],gc=change[g.id]||{};
  const get=(k,ax)=>vec(d.t,k).map((v,i)=>c[k+'.'+ax[i]]!==undefined?+c[k+'.'+ax[i]]:v);
  const own={p:get('m_LocalPosition','xyz'),q:get('m_LocalRotation','xyzw'),s:get('m_LocalScale','xyz')},up=ref(d.t,'m_Father').id;
  const u=up==='0'?{m:at,c:base,on:baseOn}:info(up);
  const on=gc.m_IsActive!==undefined?gc.m_IsActive==='1':!/m_IsActive: 0/.test(g.t);
  return{m:join(u.m,own),c:u.c+'/'+(gc.m_Name??/m_Name: (.*)/.exec(g.t)[1]),on:u.on&&on,g:g.id,layer:+/m_Layer: (\d+)/.exec(g.t)[1]}})()}
 for(const i in inst){const p=placedOf(i);if(p)res.push(...p.res)}
 for(const d of F.L)if((d.type===65||d.type===64||d.type===114)&&!d.stripped&&!removed.has(d.id)){const g=ref(d.t,'m_GameObject')?.id;let n;
  if(F.trOf[g])n=info(F.trOf[g]);else{const go=F.by[g];if(!go?.stripped)continue;const pi=ref(go.t,'m_PrefabInstance').id,p=placedOf(pi);if(!p)continue;const tr=load(inst[pi].file).trOf[ref(go.t,'m_CorrespondingSourceObject').id];if(!tr)continue;n=p.info(tr)}
  const c=change[d.id]||{};
  if(d.type===114){res.push({kind:path.basename(byGuid[ref(d.t,'m_Script').guid]||'?','.cs'),chain:n.c,m:n.m,on:n.on,t:d.t});continue}
  if(d.type===64){res.push({kind:'mesh',chain:n.c,m:n.m,on:n.on});continue}
  const get=(k)=>vec(d.t,k).map((v,i)=>c[k+'.'+'xyz'[i]]!==undefined?+c[k+'.'+'xyz'[i]]:v);
  const cen=get('m_Center'),siz=get('m_Size');
  res.push({kind:'box',chain:n.c,layer:n.layer,on:n.on&&!/m_Enabled: 0/.test(d.t),trigger:/m_IsTrigger: 1/.test(d.t),p:put(n.m,cen),q:n.m.q,half:siz.map((v,i)=>Math.abs(v*n.m.s[i])/2)})}
 const want=/m_Name: (Previous|Next|Hall|Left|Right|UpperLeft|UpperRight|Stare from \d|Beside the bed \d|Head \d|Start)$/m;
 for(const d of F.L)if(d.type===4&&!d.stripped&&want.test(F.by[ref(d.t,'m_GameObject').id].t)){const n=info(d.id);res.push({kind:'node',chain:n.c,m:n.m})}
 return{res,info};
}
module.exports={open,one,put,turn,join,A,night:()=>open(A+'/Scenes/Night.unity',one).res};
if(require.main===module){const R=module.exports.night();const k={};for(const r of R)k[r.kind]=(k[r.kind]||0)+1;console.log(JSON.stringify(k).slice(0,1500));
 const t={};for(const r of R)if(r.kind==='box'){const c=r.chain.split('/').slice(1,3).join('/')+(r.on?'':' OFF')+(r.trigger?' trig':'');t[c]=(t[c]||0)+1}console.log(t);
 for(const r of R)if(r.kind==='Room')console.log(r.chain,r.m.p.map(v=>v.toFixed(2)).join(),JSON.stringify(r.m.q.map(v=>+v.toFixed(3))))}
