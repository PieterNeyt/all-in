import fs from 'fs'
import {gait,idle} from './make.mjs'
const list=[['Driver',['Heavyset_FW','Heavyset_FR','Heavyset_ID']],['Nerd',['PigeonToed_FW','PigeonToed_FR','Depressed_ID']],['Tourist',['Rushed_FW','Rushed_FR','Rushed_ID']],['Bro',['SwingShoulders_FW','SwingShoulders_FR','Strutting_ID']],['Low',['Crouched_FW',null,'Crouched_ID']],['Afraid',['Followed_FW','Followed_FR','Followed_ID']]]
const Ch=19,isAngle=k=>k>=3&&k<=5||k==18,hz=6
const pack=(rows,scale)=>{const b=Buffer.alloc(rows.length*rows[0].length*2);let p=0;for(const r of rows)r.forEach((v,k)=>{b.writeInt16LE(Math.max(-32767,Math.min(32767,Math.round(v*scale(k)))),p);p+=2});return b.toString('base64')}
const one=n=>{if(!n)return 'null';const c=n.endsWith('_ID')?idle(n,14,hz):gait(n,n.startsWith('Followed')?6:4)
 // The head goes round without a jump at the back.
 const rows=c.rows.map(r=>r.slice(0,Ch)),k=c.quick?c.step/(1.1*Math.pow(c.quick,.45)):1
 const m=a=>rows.reduce((s,r)=>s+r[a],0)/rows.length
 console.log(n,rows.length,'k',k.toFixed(2),'pitch',m(3).toFixed(1),'yaw',m(4).toFixed(1),'up',m(1).toFixed(3))
 if(c.quick||!n.startsWith('Followed')){const y=m(4);rows.forEach(r=>{r[4]-=y;r[18]-=y})}
 return `new Move(${k.toFixed(2)}f, "${pack(rows,i=>isAngle(i)?180:8000)}")`}
let s=`// Made by Drafts/Round11/friends/Tools/write.mjs from "The 100STYLE Dataset - Ian Mason" (CC BY 4.0), as retargeted by Daniel Holden; see LICENCES.md. Not written by hand.\npublic static partial class Moves\n{\n`
for(const [who,names] of list)s+=`    // ${names.filter(x=>x).join(', ')}\n    static readonly Move[] ${who} = { ${names.map(one).join(', ')} };\n`
fs.writeFileSync(process.argv[2],s+'}\n');console.log(s.length)
