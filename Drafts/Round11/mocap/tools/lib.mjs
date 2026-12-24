import fs from 'fs'; import zlib from 'zlib';
export const qm=(a,b)=>[a[3]*b[0]+a[0]*b[3]+a[1]*b[2]-a[2]*b[1],a[3]*b[1]-a[0]*b[2]+a[1]*b[3]+a[2]*b[0],a[3]*b[2]+a[0]*b[1]-a[1]*b[0]+a[2]*b[3],a[3]*b[3]-a[0]*b[0]-a[1]*b[1]-a[2]*b[2]];
export const rot=(q,v)=>{const[x,y,z,w]=q,t=[2*(y*v[2]-z*v[1]),2*(z*v[0]-x*v[2]),2*(x*v[1]-y*v[0])];return[v[0]+w*t[0]+y*t[2]-z*t[1],v[1]+w*t[1]+z*t[0]-x*t[2],v[2]+w*t[2]+x*t[1]-y*t[0]];};
export const add=(a,b)=>[a[0]+b[0],a[1]+b[1],a[2]+b[2]],sub=(a,b)=>[a[0]-b[0],a[1]-b[1],a[2]-b[2]],mul=(a,k)=>[a[0]*k,a[1]*k,a[2]*k],dot=(a,b)=>a[0]*b[0]+a[1]*b[1]+a[2]*b[2],len=a=>Math.sqrt(dot(a,a)),cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]],norm=a=>mul(a,1/(len(a)||1));
// Metres, y up, z forward or whatever it is in the file. pos[f][joint]
export function bvh(file){const L=fs.readFileSync(file,'latin1').split(/\r?\n/);const js=[],st=[];let i=0,cur=-1,end=false;
 for(;!L[i].startsWith('MOTION');i++){const w=L[i].trim().split(/\s+/);if(w[0]=='ROOT'||w[0]=='JOINT'){js.push({name:w[1],parent:cur,ch:[]});st.push(cur);cur=js.length-1;}else if(w[0]=='End'){js.push({name:js[cur].name+'End',parent:cur,ch:[]});st.push(cur);cur=js.length-1;}else if(w[0]=='OFFSET')js[cur].off=w.slice(1).map(Number);else if(w[0]=='CHANNELS')js[cur].ch=w.slice(2);else if(w[0]=='}')cur=st.pop();}
 const n=+L[i+1].split(':')[1],dt=+L[i+2].split(':')[1];const frames=[];for(let k=0;k<n;k++)if(L[i+3+k])frames.push(L[i+3+k].trim().split(/\s+/).map(Number));
 return{js,dt,frames,n:frames.length};}
const ax={X:[1,0,0],Y:[0,1,0],Z:[0,0,1]};
export function fk(b,f){const P={},Q=[],pp=[];let c=0;const v=b.frames[f];b.js.forEach((j,i)=>{let o=j.off.slice(),q=[0,0,0,1];for(const ch of j.ch){const x=v[c++];if(ch.endsWith('position')){const k='XYZ'.indexOf(ch[0]);if(j.parent<0)o[k]=x;}else{const h=x*Math.PI/360,a=ax[ch[0]];q=qm(q,[a[0]*Math.sin(h),a[1]*Math.sin(h),a[2]*Math.sin(h),Math.cos(h)]);}}
 if(j.parent<0){pp[i]=o;Q[i]=q;}else{pp[i]=add(pp[j.parent],rot(Q[j.parent],o));Q[i]=qm(Q[j.parent],q);}P[j.name]=pp[i];});return{P,pp};}
export function png(file,w,h,px){const crcT=[...Array(256)].map((_,n)=>{for(let k=0;k<8;k++)n=n&1?0xedb88320^(n>>>1):n>>>1;return n>>>0;});const crc=b=>{let c=~0>>>0;for(const x of b)c=crcT[(c^x)&255]^(c>>>8);return(~c)>>>0;};
 const chunk=(t,d)=>{const o=Buffer.alloc(12+d.length);o.writeUInt32BE(d.length);o.write(t,4);d.copy(o,8);o.writeUInt32BE(crc(o.subarray(4,8+d.length)),8+d.length);return o;};
 const raw=Buffer.alloc((w*3+1)*h);for(let y=0;y<h;y++)px.copy(raw,y*(w*3+1)+1,y*w*3,(y+1)*w*3);const H=Buffer.alloc(13);H.writeUInt32BE(w);H.writeUInt32BE(h,4);H[8]=8;H[9]=2;
 fs.writeFileSync(file,Buffer.concat([Buffer.from([137,80,78,71,13,10,26,10]),chunk('IHDR',H),chunk('IDAT',zlib.deflateSync(raw)),chunk('IEND',Buffer.alloc(0))]));}
export class Canvas{constructor(w,h){this.w=w;this.h=h;this.p=Buffer.alloc(w*h*3,20);}dot(x,y,c,r=1){for(let j=-r;j<=r;j++)for(let i=-r;i<=r;i++){const a=Math.round(x)+i,b=Math.round(y)+j;if(a>=0&&b>=0&&a<this.w&&b<this.h){const k=(b*this.w+a)*3;this.p[k]=c[0];this.p[k+1]=c[1];this.p[k+2]=c[2];}}}line(a,b,c,r=1){const n=Math.ceil(Math.hypot(b[0]-a[0],b[1]-a[1]))||1;for(let i=0;i<=n;i++)this.dot(a[0]+(b[0]-a[0])*i/n,a[1]+(b[1]-a[1])*i/n,c,r);}save(f){png(f,this.w,this.h,this.p);}}
