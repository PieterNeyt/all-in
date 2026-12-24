import fs from 'fs'; import zlib from 'zlib'
const [,,url,out,...want]=process.argv
const size=+(await fetch(url,{method:'HEAD'})).headers.get('content-length')
const get=async(a,b)=>{const r=await fetch(url,{headers:{Range:`bytes=${a}-${b}`}});if(r.status!=206){console.log(r.status,'no ranges');process.exit(1)}return Buffer.from(await r.arrayBuffer())}
const list=out+'/zip.json'
if(!fs.existsSync(list)){const t=await get(size-70000,size-1);const e=t.lastIndexOf(Buffer.from([0x50,0x4b,5,6]));let n=t.readUInt32LE(e+12),o=t.readUInt32LE(e+16);const z=t.lastIndexOf(Buffer.from([0x50,0x4b,6,6]));if(z>=0){n=Number(t.readBigUInt64LE(z+40));o=Number(t.readBigUInt64LE(z+48))}const d=await get(o,o+n-1),l=[];for(let p=0;p<d.length&&d.readUInt32LE(p)==0x02014b50;){const f=d.readUInt16LE(p+28),x=d.readUInt16LE(p+30),c=d.readUInt16LE(p+32);const v=[d.readUInt32LE(p+24),d.readUInt32LE(p+20),d.readUInt32LE(p+42)];for(let q=p+46+f;q<p+46+f+x;){const id=d.readUInt16LE(q),k=d.readUInt16LE(q+2);if(id==1){let r=q+4;for(let i=0;i<3;i++)if(v[i]==0xffffffff){v[i]=Number(d.readBigUInt64LE(r));r+=8}}q+=4+k}l.push({m:d.readUInt16LE(p+10),c:v[1],u:v[0],o:v[2],n:d.toString('utf8',p+46,p+46+f)});p+=46+f+x+c}fs.writeFileSync(list,JSON.stringify(l))}
const l=JSON.parse(fs.readFileSync(list));console.log(size,l.length,l.slice(0,12).map(e=>e.n+' '+e.u).join('\n'))
for(const w of want){const f=out+'/'+w;if(fs.existsSync(f))continue;const e=l.find(e=>e.n.split('/').pop()==w);if(!e){console.log('no',w);continue}
const h=await get(e.o,Math.min(size-1,e.o+e.c+800)),s=30+h.readUInt16LE(26)+h.readUInt16LE(28),raw=h.subarray(s,s+e.c);fs.writeFileSync(f,e.m?zlib.inflateRawSync(raw):raw);console.log(w,e.u)}
