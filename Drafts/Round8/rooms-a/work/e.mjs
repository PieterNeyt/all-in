import fs from 'fs';
export function edit(file, pairs){let x=fs.readFileSync(file,'utf8').replace(/\r/g,'');for(const [a,b] of pairs){const n=x.split(a).length-1;if(n!==1){console.log('MISS',n,file,a.slice(0,80));continue}x=x.replace(a,()=>b)}fs.writeFileSync(file,x)}
