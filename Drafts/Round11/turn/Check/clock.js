// One time: every line of the trials that looks at the time of the computer looks at the clock of NightHands. Unique blocks for FIXES.md.
const fs=require('fs');const root=process.argv[2];let out='';
const jobs={'NightHands.cs':[l=>!/Clock =>|\bend\)|\bend\) =|this\.shots/.test(l),'Clock'],'NightTour.cs':[l=>!/Debug\.Log|Task\.Yield/.test(l),'NightHands.Clock'],'NightFour.cs':[l=>!/Debug\.Log/.test(l),'NightHands.Clock']};
for(const f in jobs){const [ok,to]=jobs[f];let L=fs.readFileSync(root+'/Assets/Scripts/Night/'+f,'utf8').replace(/\r/g,'').split('\n');out+=`\nAssets/Scripts/Night/${f}\n`;
 for(let i=0;i<L.length;i++){if(!L[i].includes('Time.realtimeSinceStartup')||!ok(L[i]))continue;
  let a=i,b=i;const all=()=>'\n'+L.join('\n')+'\n';const uniq=()=>all().split(L.slice(a,b+1).join('\n')+'\n').length===2;while(!uniq()){if(a>0)a--;if(!uniq())b++}
  const o=L.slice(a,b+1).join('\n');L[i]=L[i].split('Time.realtimeSinceStartup').join(to);out+='OLD\n```\n'+o+'\n```\nNEW\n```\n'+L.slice(a,b+1).join('\n')+'\n```\n';}}
fs.writeFileSync(process.argv[3],out);
