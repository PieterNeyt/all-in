// Makes FIXES.md out of the changed copies: small blocks whose old text occurs once in the file of the game.
import fs from 'fs';import {execSync} from 'child_process';
const root='../../../../',rd=f=>fs.readFileSync(f,'utf8').replace(/\r/g,'');
const files=process.argv.slice(2);let out='# Blocks of rooms-a\n';
for(const f of files){
 const a=rd(root+f).split('\n'),src=a.join('\n');let d='';
 fs.writeFileSync('a.txt',src);fs.writeFileSync('b.txt',rd(f));
 try{execSync('git diff --no-index --minimal -U0 a.txt b.txt')}catch(e){d=e.stdout.toString()}
 const b=rd(f).split('\n');let hs=[...d.matchAll(/^@@ -(\d+)(?:,(\d+))? \+(\d+)(?:,(\d+))? @@/gm)].map(m=>{let[as,an,bs,bn]=[+m[1],m[2]===undefined?1:+m[2],+m[3],m[4]===undefined?1:+m[4]];if(!an)as++;if(!bn)bs++;return{as:as-1,ae:as-1+an,bs:bs-1,be:bs-1+bn}});
 const m=[];for(const h of hs){const l=m[m.length-1];if(l&&h.as-l.ae<=2){l.ae=h.ae;l.be=h.be}else m.push(h)}
 let text=src;for(let i=0;i<m.length;i++){const h=m[i];const once=()=>h.ae>h.as&&text.split(a.slice(h.as,h.ae).join('\n')+'\n').length===2&&a.slice(h.as,h.ae).some(x=>x.trim().length>1);
  let up=true;while(!once()){const p=m[i-1],n=m[i+1];const cu=!p||h.as>p.ae,cd=!n||h.ae<n.as;if(up&&cu||!cd){h.as--;h.bs--}else{h.ae++;h.be++}up=!up}
  text=text.replace(a.slice(h.as,h.ae).join('\n')+'\n',()=>b.slice(h.bs,h.be).join('\n')+'\n');
  out+=`\n${f}\n\nOLD\n\`\`\`\n${a.slice(h.as,h.ae).join('\n')}\n\`\`\`\nNEW\n\`\`\`\n${b.slice(h.bs,h.be).join('\n')}\n\`\`\`\n`}
}
fs.writeFileSync('../FIXES.md',out);
