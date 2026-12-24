import {load,sub,add,mul,dot,cross,len,norm,mid} from './bvh.mjs'
export const smooth=(a,s)=>{const r=Math.ceil(s*2.5),w=[];for(let k=-r;k<=r;k++)w.push(Math.exp(-k*k/2/s/s));return a.map((_,i)=>{let t=0,q=Array.isArray(a[0])?a[0].map(()=>0):0;for(let k=-r;k<=r;k++){const j=Math.min(a.length-1,Math.max(0,i+k)),x=a[j];t+=w[k+r];if(Array.isArray(q))for(let c=0;c<q.length;c++)q[c]+=x[c]*w[k+r];else q+=x*w[k+r]}return Array.isArray(q)?q.map(v=>v/t):q/t})}
const D=180/Math.PI
export const Leg=.785,Arm=.512
// Where a foot is lifted and put down, from how fast its toes and ankle go.
export function track(name,still){
 const f=load('style/'+name+'.bvh'),n=f.length,o={f,n}
 const hips=f.map(x=>mid(x.LeftUpLeg,x.RightUpLeg))
 o.hips=hips
 const face=smooth(f.map(x=>{const r=add(sub(x.RightUpLeg,x.LeftUpLeg),sub(x.RightArm,x.LeftArm));const h=cross([r[0],0,r[2]],[0,1,0]);return norm([h[0],0,h[2]])}),still?40:22).map(norm)
 const path=smooth(hips,still?90:20)
 o.vel=path.map((_,i)=>{const a=Math.max(0,i-5),b=Math.min(n-1,i+5);const d=mul(sub(path[b],path[a]),60/(b-a));return [d[0],0,d[2]]})
 // Forward is where he goes, or where he looks when he stands.
 o.fwd=still?face:o.vel.map((v,i)=>len(v)>.3?norm(v):face[i])
 o.path=path
 o.foot=['Left','Right'].map(s=>{const t=smooth(f.map(x=>x[s+'ToeBase']),1.2),a=smooth(f.map(x=>x[s+'Foot']),1.2);const sp=t.map((_,i)=>{const p=Math.max(0,i-1),q=Math.min(n-1,i+1);const d=sub(t[q],t[p]);return Math.hypot(d[0],d[2])*60/(q-p)});return {t,a,sp}})
 return o}
export function cycles(o,quiet){
 const {n,foot,vel}=o,ups=[[],[]]
 for(let s=0;s<2;s++){const g=foot[s];let down=true,since=0;for(let i=1;i<n-1;i++){const v=len(vel[i]);if(v<.3){down=true;continue}const isUp=g.sp[i]>v*.75;if(down&&isUp&&i-since>4){down=false;since=i;ups[s].push({up:i})}else if(!down&&!isUp&&i-since>4){down=true;since=i;ups[s][ups[s].length-1].down=i}}}
 const L=ups[0].filter(u=>u.down),R=ups[1].filter(u=>u.down),out=[]
 for(let k=0;k+1<L.length;k++){const a=L[k],b=L[k+1],T=b.up-a.up,r=R.find(u=>u.up>a.up&&u.up<b.up);if(!r||r.down>b.up+T*.6)continue
  const m=a.up,e=b.up,turn=Math.acos(Math.min(1,dot(o.fwd[m],o.fwd[Math.min(n-1,e)])))*D,v0=len(vel[m]),v1=len(vel[e]),v=len([o.path[e][0]-o.path[m][0],0,o.path[e][2]-o.path[m][2]])/T*60
  out.push({a,r,b,T,turn,v,steady:Math.abs(v1-v0)/v,share:((a.down-a.up)+(r.down-r.up))/T,half:(r.up-a.up)/T,at:m})}
 return out}
if(process.argv[2]&&import.meta.url.endsWith(process.argv[1].split(/[\\/]/).pop()))for(const s of process.argv.slice(2)){const o=track(s),c=cycles(o).filter(c=>c.turn<12&&c.steady<.15&&Math.abs(c.half-.5)<.1);const m=k=>{const x=c.map(k).sort((a,b)=>a-b);return x.length?x[x.length>>1]:NaN}
 const quick=m(c=>c.v)/Math.sqrt(9.81*Leg),step=m(c=>c.v*c.T/120)/Leg
 let run=0,best=0,last=-1;for(const x of c){run=last==x.at?run+1:1;best=Math.max(best,run);last=x.b.up}
 console.log(s.padEnd(18),'cycles',c.length,'row',best,'v',m(c=>c.v).toFixed(2),'quick',quick.toFixed(2),'step/leg',step.toFixed(2),'vs ours',(step/(1.1*quick**.45)).toFixed(2),'share',m(c=>c.share).toFixed(2))}
