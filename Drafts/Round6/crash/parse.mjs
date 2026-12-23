import fs from 'fs';
// usage: node parse.mjs data.unity3d outdir
const f=process.argv[2],out=process.argv[3];
const b=fs.readFileSync(f);
let p=0;const cstr=()=>{let e=b.indexOf(0,p);const s=b.toString('latin1',p,e);p=e+1;return s};
cstr();const ver=b.readUInt32BE(p);p+=4;cstr();const uv=cstr();
const size=Number(b.readBigUInt64BE(p));p+=8;const cs=b.readUInt32BE(p);p+=4;const us=b.readUInt32BE(p);p+=4;const flags=b.readUInt32BE(p);p+=4;
if(ver>=7)p=(p+15)&~15;
console.log({ver,uv,size,disk:b.length,cs,us,flags:flags.toString(16)});
function lz4(src,n){const d=Buffer.alloc(n);let i=0,o=0;while(i<src.length){const t=src[i++];let l=t>>4;if(l==15){let x;do{x=src[i++];l+=x}while(x==255)}src.copy(d,o,i,i+l);i+=l;o+=l;if(i>=src.length)break;const off=src[i]|src[i+1]<<8;i+=2;let m=t&15;if(m==15){let x;do{x=src[i++];m+=x}while(x==255)}m+=4;for(let k=0;k<m;k++){d[o]=d[o-off];o++}}if(o!=n)throw new Error('lz4 '+o+' '+n);return d}
const dec=(s,n,c)=>c==0?s:lz4(s,n);
let info; if(flags&0x80)info=b.subarray(b.length-cs);else{info=b.subarray(p,p+cs);p+=cs}
info=dec(info,us,flags&63);if(flags&0x200)p=(p+15)&~15;
let q=16;const nb=info.readUInt32BE(q);q+=4;const blocks=[];for(let i=0;i<nb;i++){blocks.push([info.readUInt32BE(q),info.readUInt32BE(q+4),info.readUInt16BE(q+8),info.readBigUInt64BE(q+10)]);q+=18}
const nn=info.readUInt32BE(q);q+=4;const nodes=[];for(let i=0;i<nn;i++){const off=Number(info.readBigUInt64BE(q)),sz=Number(info.readBigUInt64BE(q+8)),fl=info.readUInt32BE(q+16);q+=20;const e=info.indexOf(0,q);nodes.push({off,sz,fl,name:info.toString('utf8',q,e)});q=e+1}
console.log(blocks.slice(0,4));let tot=0;const starts=[];let pp=p;for(const x of blocks){starts.push([tot,p+Number(x[3])]);tot+=x[0];pp=p+Number(x[3])+x[1]}
console.log({blocks:nb,uncompressed:tot,endOfBlocks:pp});
for(const n of nodes){console.log(n.name,n.off,n.sz,n.fl);
 if(!/^(level\d+|globalgamemanagers)/.test(n.name)&&!/^sharedassets\d+\.assets$/.test(n.name))continue;
 const d=Buffer.alloc(n.sz);for(let i=0;i<nb;i++){const s=starts[i][0],l=blocks[i][0];if(s+l<=n.off||s>=n.off+n.sz)continue;const u=dec(b.subarray(starts[i][1],starts[i][1]+blocks[i][1]),l,blocks[i][2]&63);const a=Math.max(s,n.off),z=Math.min(s+l,n.off+n.sz);u.copy(d,a-n.off,a-s,z-s)}
 fs.writeFileSync(out+'/'+n.name,d)}
