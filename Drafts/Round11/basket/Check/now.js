const {pts,basket,Wide}=require('./env');
const out=[];for(const p of basket.p){const k=Math.round(p[1]/.02),r=Math.hypot(p[0],p[2]);if(p[1]<.3)out[k]=Math.max(out[k]||0,r)}
console.log('profile',out.map((x,i)=>(i*.02).toFixed(2)+':'+x.toFixed(3)).join(' '),'top',Math.max(...basket.p.map(p=>p[1])));
console.log('points',pts.length);
const R=y=>y<0||y>.27?0:(Wide(y)+(y>.23?.0145:.018));
function at(b,label){const worst={};for(const p of pts){const y=p[1]-b[1];if(y<0||y>.267)continue;const d=R(y)-Math.hypot(p[0]-b[0],p[2]-b[2]);if(d>0&&d>(worst[p[3]]?.d||0))worst[p[3]]={d,p}}
 console.log(label,b.map(x=>x.toFixed(3)).join(' '),Object.entries(worst).map(([k,v])=>`${k} ${(v.d*100).toFixed(1)}cm at y ${v.p[1].toFixed(2)}`).join('; ')||'free')}
const rest=[1,.55,.7],high=[.98,1.75,.62];
for(let i=0;i<=12;i++){const t=i/12;at(rest.map((x,k)=>x+(high[k]-x)*t).map((x,k)=>k==0?x+.02*Math.sin(t*Math.PI):x),'now '+t.toFixed(2))}
// free column: smallest free distance around a vertical axis
const col=pts.filter(p=>p[1]>.5&&p[1]<2.12);
for(const lowY of [.55,.62,.7,.9]){const res=[];
for(let phi=30;phi<=90;phi+=2.5)for(let r=.8;r<=1.25;r+=.02){const x=r*Math.sin(phi/57.29578),z=1.366-r*Math.cos(phi/57.29578);let m=9,who;for(const p of col){const y=p[1]-lowY;if(y<-.005)continue;const need=y>.2?.2345:R(Math.max(0,y));const d=Math.hypot(p[0]-x,p[2]-z)-need;if(d<m){m=d;who=p[3]}}res.push([m,phi,r,x,z,who])}
res.sort((a,b)=>b[1]*0+b[0]-a[0]);console.log('low',lowY);
for(const want of [.02,.03,.04,.05,.06]){const f=res.filter(q=>q[0]>=want).sort((a,b)=>b[2]-a[2])[0];if(f)console.log(' clear',want,'farthest from the room: phi',f[1],'r',f[2].toFixed(2),'x',f[3].toFixed(3),'z',f[4].toFixed(3),f[5],f[0].toFixed(3))}}
