// Places where one body can stand and the other one cannot come within 0.75 m.
import fs from 'fs';
for(const f of fs.readdirSync(process.env.OUT).filter(f=>f.endsWith(' thin.json'))){const r=k=>JSON.parse(fs.readFileSync(process.env.OUT+'/'+f.replace('thin',k))),t=r('thin'),b=r('big');
 for(const [n,a,o] of [['thin',t,b],['big',b,t]]){const lone=a.filter(p=>!o.some(q=>Math.hypot(p[0]-q[0],p[2]-q[2])<.75&&Math.abs(p[1]-q[1])<.5)),g=[];for(const p of lone){const h=g.find(h=>h.some(q=>Math.hypot(p[0]-q[0],p[1]-q[1],p[2]-q[2])<.8));h?h.push(p):g.push([p])}console.log(f.slice(0,-10),'only',n,g.map(h=>`${h.length} around ${h[0].map(a=>a.toFixed(1))}`).join('; ')||'nowhere')}}
