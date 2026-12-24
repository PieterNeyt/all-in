// When a sound is loud after it starts: node onset.js <wav ...>
const fs=require('fs');
for(const f of process.argv.slice(2)){const b=fs.readFileSync(f);let p=12,r,c,d,n;while(p<b.length){const id=b.toString('latin1',p,p+4),s=b.readUInt32LE(p+4);if(id==='fmt ')[c,r]=[b.readUInt16LE(p+10),b.readUInt32LE(p+12)];if(id==='data'){d=p+8;n=s;break}p+=8+s+(s&1)}
const bits=b.readUInt16LE(34),w=bits/8,m=[];for(let i=d;i+w*c<=d+n;i+=w*c){let x=0;for(let k=0;k<c;k++)x=Math.max(x,Math.abs(b.readIntLE(i+k*w,w)));m.push(x)}
const top=m.reduce((a,x)=>Math.max(a,x),0),at=q=>(m.findIndex(x=>x>=q*top)/r*1000).toFixed(0);console.log(f.split('/').pop(),`${(m.length/r).toFixed(2)} s, 10% at ${at(.1)} ms, half at ${at(.5)} ms, top at ${at(1)} ms`)}
