// Edited copies of game files (Check/Edited) become OLD/NEW blocks in FIXES.md: node blocks.js
const fs=require('fs'),path=require('path'),{spawnSync}=require('child_process');
const here=__dirname,root=path.resolve(here,'../../Base');
let out='# rooms-dining: changes to existing files (made by Check/blocks.js; put in after castle and rooms-a)\n';
for(const f of fs.readdirSync(here+'/Edited').filter(f=>f.endsWith('.cs'))){
  const rel=['Assets/Editor/Models/','Assets/Editor/','Assets/Scripts/','Assets/Editor/Sounds/'].map(d=>d+f).find(p=>fs.existsSync(root+'/'+p));
  const rd=p=>fs.readFileSync(p,'utf8').replace(/\r/g,'').split('\n');
  const a=rd(root+'/'+rel),b=rd(here+'/Edited/'+f),text=a.join('\n');
  const tmp=process.env.TEMP+'/dining-a',tmq=process.env.TEMP+'/dining-b';fs.writeFileSync(tmp,a.join('\n'));fs.writeFileSync(tmq,b.join('\n'));
  const d=spawnSync('git',['diff','--no-index','-U0',tmp,tmq],{encoding:'utf8',maxBuffer:1e8}).stdout;
  let h=[...d.matchAll(/^@@ -(\d+)(?:,(\d+))? \+(\d+)(?:,(\d+))? @@/gm)].map(m=>{const n=m[2]===undefined?1:+m[2],k=m[4]===undefined?1:+m[4];let i=+m[1]-1,j=+m[3]-1;if(n===0)i++;if(k===0)j++;return{i,n,j,k}});
  if(!h.length)continue;
  const once=x=>text.split(x).length===2;
  // Grown until the old text is there once.
  for(let q=0;q<h.length;q++){const g=h[q];
    while(true){
      if(g.n>0){const o=a.slice(g.i,g.i+g.n).join('\n')+'\n';if(o.trim()&&once(o)){break}}
      const up=g.i>0;if(g.n>0&&g.grown%2===1&&g.i+g.n<a.length){g.n++;g.k++}else if(up){g.i--;g.j--;g.n++;g.k++}g.grown=(g.grown||0)+1;if(g.grown>40)throw f+' '+g.i;
    }
    if(q>0){const p=h[q-1];if(p.i+p.n>=g.i){const end=g.i+g.n,ej=g.j+g.k;p.n=Math.max(p.i+p.n,end)-p.i;p.k=ej-p.j;h.splice(q,1);q--;}}
  }
  out+=`\n## ${rel}\n`;
  for(const g of h)out+='OLD\n```\n'+a.slice(g.i,g.i+g.n).join('\n')+'\n```\nNEW\n```\n'+(g.k?b.slice(g.j,g.j+g.k).join('\n')+'\n':'')+'```\n';
}
out+=fs.readFileSync(here+'/castle.md','utf8');
fs.writeFileSync(here+'/../FIXES.md',out);console.log(out.split('\nOLD\n').length-1,'blocks');
