// Reads the doorways and sizes of the rooms out of Night.unity: node scene.js
const fs=require('fs'),path=require('path');
const t=fs.readFileSync(path.resolve(__dirname,'../../../../Assets/Scenes/Night.unity'),'utf8');
const d={};for(const x of t.split('\n--- !u!')){const m=/^(\d+) &(-?\d+)/.exec(x);if(m)d[m[2]]=x}
const v=s=>{const o={};for(const m of s.matchAll(/(\w): (-?[\d.e-]+)/g))o[m[1]]=+m[2];return o};
const f=(x,k)=>{const m=new RegExp('\\n  '+k+': (.*)').exec(x);return m?m[1]:null};
const id=s=>/fileID: (-?\d+)/.exec(s||'')?.[1];
function q(a,b){return{x:a.w*b.x+a.x*b.w+a.y*b.z-a.z*b.y,y:a.w*b.y-a.x*b.z+a.y*b.w+a.z*b.x,z:a.w*b.z+a.x*b.y-a.y*b.x+a.z*b.w,w:a.w*b.w-a.x*b.x-a.y*b.y-a.z*b.z}}
function r(a,p){const c=q(q(a,{...p,w:0}),{x:-a.x,y:-a.y,z:-a.z,w:a.w});return{x:c.x,y:c.y,z:c.z}}
function pose(tr,root){let p={x:0,y:0,z:0},o={x:0,y:0,z:0,w:1};while(tr&&tr!=root&&d[tr]){const lp=v(f(d[tr],'m_LocalPosition')||''),lr=v(f(d[tr],'m_LocalRotation')||'');if(lp.x===undefined){p.stripped=1;break}const s=r(lr,p);p={x:s.x+lp.x,y:s.y+lp.y,z:s.z+lp.z};o=q(lr,o);tr=id(f(d[tr],'m_Father'))}return{p,o,end:tr}}
const trOf=go=>Object.keys(d).find(k=>/^4 /.test(d[k])&&id(f(d[k],'m_GameObject'))==go);
for(const k in d){const x=d[k];if(!/^114 /.test(x))continue;
 if(/\n  Ports:\n/.test(x)&&/\n  Bounds:/.test(x)){const root=trOf(id(f(x,'m_GameObject')));console.log('ROOM',f(x,'Name'),/Bounds:\n(.*)\n(.*)/.exec(x).slice(1).join(' '));
  for(const m of x.matchAll(/- Name: (\w+)\n    At: \{fileID: (-?\d+)/g)){const a=pose(m[2],root),z=r(a.o,{x:0,y:0,z:1});console.log('  ',m[1],Object.values(a.p).map(n=>(+n).toFixed(2)).join(','),'out',Object.values(z).map(n=>n.toFixed(1)).join(','))}}
 if(/\n  Ties: /.test(x)){const go=id(f(x,'m_GameObject')),tr=trOf(go);console.log('FRONT',JSON.stringify(pose(tr)),'solid on',id(f(d[id(f(x,'Solid'))],'m_GameObject'))==go)}}
