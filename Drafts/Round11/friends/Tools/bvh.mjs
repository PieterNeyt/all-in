import fs from 'fs'
export const sub=(a,b)=>[a[0]-b[0],a[1]-b[1],a[2]-b[2]],add=(a,b)=>[a[0]+b[0],a[1]+b[1],a[2]+b[2]],mul=(a,f)=>[a[0]*f,a[1]*f,a[2]*f],dot=(a,b)=>a[0]*b[0]+a[1]*b[1]+a[2]*b[2],cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]],len=a=>Math.sqrt(dot(a,a)),norm=a=>mul(a,1/len(a)),mid=(a,b)=>mul(add(a,b),.5)
const mm=(a,b)=>{const r=new Array(9);for(let i=0;i<3;i++)for(let j=0;j<3;j++)r[i*3+j]=a[i*3]*b[j]+a[i*3+1]*b[3+j]+a[i*3+2]*b[6+j];return r},mv=(m,v)=>[m[0]*v[0]+m[1]*v[1]+m[2]*v[2],m[3]*v[0]+m[4]*v[1]+m[5]*v[2],m[6]*v[0]+m[7]*v[1]+m[8]*v[2]]
const D=Math.PI/180
const zyx=(z,y,x)=>{const[cz,sz,cy,sy,cx,sx]=[Math.cos(z*D),Math.sin(z*D),Math.cos(y*D),Math.sin(y*D),Math.cos(x*D),Math.sin(x*D)];return mm(mm([cz,-sz,0,sz,cz,0,0,0,1],[cy,0,sy,0,1,0,-sy,0,cy]),[1,0,0,0,cx,-sx,0,sx,cx])}
export const Keep=['Hips','Spine3','Neck','Head','HeadEnd','LeftArm','LeftForeArm','LeftHand','RightArm','RightForeArm','RightHand','LeftUpLeg','LeftLeg','LeftFoot','LeftToeBase','RightUpLeg','RightLeg','RightFoot','RightToeBase']
// Places in metres with x to the right, y up and z ahead, as in Unity. 60 a second.
export function load(file){
 const cache=file+'.json';if(fs.existsSync(cache))return JSON.parse(fs.readFileSync(cache))
 const s=fs.readFileSync(file,'latin1'),at=s.indexOf('MOTION'),J=[];let up=[],end=false,ch=0
 for(const l of s.slice(0,at).split('\n')){const w=l.trim().split(/\s+/);if(w[0]=='ROOT'||w[0]=='JOINT'){J.push({n:w[1],p:up.length?up[up.length-1]:-1,c:0});up.push(J.length-1)}else if(w[0]=='End'){end=true;up.push(-9)}else if(w[0]=='}')up.pop();else if(w[0]=='CHANNELS'){const j=J[J.length-1];j.c=ch;j.k=+w[1];ch+=+w[1]}}
 const need=new Set();for(const k of Keep){let i=J.findIndex(j=>j.n==k);if(i<0)throw 'no '+k;for(;i>=0;i=J[i].p)need.add(i)}
 const use=[...need].sort((a,b)=>a-b),out=[]
 let p=s.indexOf('\n',s.indexOf('Frame Time'))+1
 while(p<s.length){let e=s.indexOf('\n',p);if(e<0)e=s.length;const v=s.slice(p,e).trim().split(/\s+/).map(Number);p=e+1;if(v.length<ch)continue
  const R={},P={},f={};for(const i of use){const j=J[i],q=v.slice(j.c,j.c+6),r=zyx(q[3],q[4],q[5]);if(j.p<0){R[i]=r;P[i]=q.slice(0,3)}else{R[i]=mm(R[j.p],r);P[i]=add(P[j.p],mv(R[j.p],q.slice(0,3)))}
   if(Keep.includes(j.n)){f[j.n]=[-P[i][0]/100,P[i][1]/100,P[i][2]/100].map(x=>+x.toFixed(5));if(j.n=='Head'){const m=R[i];f.turn=[-m[2],m[5],m[8]].map(x=>+x.toFixed(4));f.turnUp=[-m[1],m[4],m[7]].map(x=>+x.toFixed(4))}}}
  out.push(f)}
 fs.writeFileSync(cache,JSON.stringify(out));return out}
