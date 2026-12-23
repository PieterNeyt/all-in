// Makes blocks of the difference between two folders: node blocks.mjs <before> <after> <file in Assets>...
import fs from 'fs';import {spawnSync} from 'child_process';
const [before,after,...files]=process.argv.slice(2);let out='';
for(const f of files){
  const o=fs.readFileSync(before+'/'+f,'utf8').split('\n'),n=fs.readFileSync(after+'/'+f,'utf8').split('\n');
  const d=spawnSync('git',['diff','--no-index','-U0',before+'/'+f,after+'/'+f],{encoding:'utf8'}).stdout;
  let hunks=[...d.matchAll(/^@@ -(\d+)(?:,(\d+))? \+(\d+)(?:,(\d+))? @@/gm)].map(m=>{let a=+m[1],ac=m[2]===undefined?1:+m[2],b=+m[3],bc=m[4]===undefined?1:+m[4];if(!ac)a++;if(!bc)b++;return{a:a-1,ae:a-1+ac,b:b-1,be:b-1+bc}});
  hunks=hunks.reduce((all,h)=>{const l=all[all.length-1];if(l&&h.a-l.ae<4){l.ae=h.ae;l.be=h.be}else all.push(h);return all},[]);
  const count=(t,s)=>t.split(s).length-1;let text=o.join('\n');out+=`## ${f}\n`;
  for(let i=0;i<hunks.length;i++){
    const h={...hunks[i]};let last=i;
    for(let turn=0;;turn++){
      const s=o.slice(h.a,h.ae).join('\n')+'\n';
      if(h.ae>h.a&&s.trim()&&count(text,s)===1)break;
      const next=hunks[last+1];
      if(turn%2===0&&h.a>0&&!(i>0&&h.a<=hunks[i-1].ae)){h.a--;h.b--}
      else if(next&&h.ae>=next.a){h.ae=next.ae;h.be=next.be;last++}
      else{h.ae++;h.be++}
    }
    const s=o.slice(h.a,h.ae).join('\n')+'\n',t=n.slice(h.b,h.be).join('\n')+'\n';
    text=text.replace(s,()=>t);hunks[last]={...h};i=last;
    out+='OLD\n```\n'+s+'```\nNEW\n```\n'+t+'```\n\n';
  }
  if(text!==n.join('\n'))console.error('NOT THE SAME',f);
}
process.stdout.write(out);
