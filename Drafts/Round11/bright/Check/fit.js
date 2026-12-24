// How far a drawing is from the picture out of Unity: node fit.js <unity.png> <drawing.png> ...
const fs=require('fs'),z=require('zlib');
function png(f){const b=fs.readFileSync(f);let p=8,w,h,ch,d=[];while(p<b.length){const n=b.readUInt32BE(p),k=b.toString('latin1',p+4,p+8),c=b.subarray(p+8,p+8+n);if(k=='IHDR'){w=c.readUInt32BE(0);h=c.readUInt32BE(4);ch=c[9]==6?4:3}if(k=='IDAT')d.push(c);p+=n+12}
const r=z.inflateSync(Buffer.concat(d)),s=w*ch,o=Buffer.alloc(s*h);for(let y=0;y<h;y++){const t=r[y*(s+1)];for(let x=0;x<s;x++){const a=x>=ch?o[y*s+x-ch]:0,u=y?o[(y-1)*s+x]:0,q=x>=ch&&y?o[(y-1)*s+x-ch]:0;let v=r[y*(s+1)+1+x];if(t==1)v+=a;else if(t==2)v+=u;else if(t==3)v+=(a+u)>>1;else if(t==4){const e=a+u-q,A=Math.abs(e-a),B=Math.abs(e-u),C=Math.abs(e-q);v+=A<=B&&A<=C?a:B<=C?u:q}o[y*s+x]=v}}
return{w,h,l:(x,y)=>{const i=y*s+x*ch;return .2126*o[i]+.7152*o[i+1]+.0722*o[i+2]}}}
// Blocks of 1/48 x 1/27 of the picture, medians.
function blocks(i){const B=[];for(let by=0;by<27;by++)for(let bx=0;bx<48;bx++){const v=[];for(let y=0;y<10;y++)for(let x=0;x<10;x++)v.push(i.l(Math.floor((bx+(x+.5)/10)*i.w/48),Math.floor((by+(y+.5)/10)*i.h/27)));v.sort((a,b)=>a-b);B.push(v[50])}return B}
const u=blocks(png(process.argv[2]));for(const f of process.argv.slice(3)){const d=blocks(png(f));let e=0,n=0,su=0,sd=0;u.forEach((v,i)=>{if(v<25&&d[i]<25){e+=Math.abs(v-d[i]);su+=v;sd+=d[i];n++}});console.log(f.split('/').pop().padEnd(40),'dark blocks',n,'error',(e/n).toFixed(2),'unity mean',(su/n).toFixed(2),'drawn mean',(sd/n).toFixed(2))}
