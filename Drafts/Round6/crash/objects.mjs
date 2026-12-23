import fs from 'fs';
const b=fs.readFileSync(process.argv[2]);let p=0x30;
const data=Number(b.readBigUInt64BE(0x20));
const al=()=>p=(p+3)&~3;const i32=()=>{p+=4;return b.readInt32LE(p-4)};const i64=()=>{p+=8;return b.readBigInt64LE(p-8)};
const cs=()=>{const e=b.indexOf(0,p);const s=b.toString('utf8',p,e);p=e+1;return s};
cs();i32();const tt=b[p++];const n=i32();const types=[];
for(let i=0;i<n;i++){const c=i32();const st=b[p++];const si=b.readInt16LE(p);p+=2;let sh='';if(c==114||c<0||si>=0){sh=b.toString('hex',p,p+16);p+=16}const h=b.toString('hex',p,p+16);p+=16;types.push({c,si,sh,h})}
const no=i32();const obj=[];for(let i=0;i<no;i++){al();const id=i64();const st=Number(i64());const sz=i32();const t=i32();obj.push({id,st,sz,t,c:types[t]?.c})}
const ns=i32();const scr=[];for(let i=0;i<ns;i++){const f=i32();al();scr.push([f,i64()])}
const ne=i32();const ext=[];for(let i=0;i<ne;i++){cs();p+=20;ext.push(cs())}
console.log({tt,types:n,objects:no,scripts:ns,ext,end:p});
const by={};for(const o of obj){const k=o.t;(by[k]??={c:o.c,n:0,min:1e9,max:0}).n++;by[k].min=Math.min(by[k].min,o.sz);by[k].max=Math.max(by[k].max,o.sz)}
for(const k in by){const t=types[k],x=by[k];if(t.c==114||t.c==115)console.log(k,t.c,'scriptIdx',t.si,t.si>=0?scr[t.si]?.join(':'):'',t.sh,'hash',t.h,'n',x.n,'size',x.min,x.max)}
obj.sort((a,c)=>a.st-c.st);let bad=0;for(let i=0;i<obj.length;i++){const o=obj[i];if(o.st+o.sz>b.length-data||(i&&obj[i-1].st+obj[i-1].sz>o.st))bad++}
console.log('out of bounds/overlap',bad,'end of last',obj.at(-1).st+obj.at(-1).sz,'of',b.length-data);
if(process.argv[3])for(const o of obj)if(String(o.t)==process.argv[3]||String(o.id)==process.argv[3])console.log(o.id,o.sz,b.toString('hex',data+o.st,data+o.st+Math.min(o.sz,160)));
