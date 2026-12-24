// The new place against the same points: how much room there is, at every height of the way, empty and full; and the rope.
const {pts,Wide}=require('./env');
const P=[1,2.95,1.14],LOW=.62,HIGH=1.75,R=y=>y<-.005?-9:y>.31?-9:Wide(Math.max(0,y))+(y>.23?.0145:.018);
const near=(f,skip)=>{let m=[9];for(const p of pts){if(skip&&skip.test(p[3]))continue;const d=f(p);if(d<m[0])m=[d,p[3],p.slice(0,3).map(x=>x.toFixed(2)).join(' ')]}return m};
for(let i=0;i<=12;i++){const t=i/12,y=LOW+(HIGH-LOW)*t,x=P[0]+.02*Math.sin(t*Math.PI);
 const m=near(p=>{const h=p[1]-y;if(h<-.3||h>.62)return 9;const flat=Math.hypot(p[0]-x,p[2]-P[2]);if(h<0)return Math.hypot(Math.max(0,flat-.183),h);if(h<.31)return flat-R(h);const cone=h<.43?.21+(h-.235)/.195*(.13-.21):Math.max(0,.13*(1-(h-.43)/.17));return flat-cone-.0062});
 console.log('after',t.toFixed(2),'x',x.toFixed(3),'bottom',y.toFixed(2),'free',(m[0]*100).toFixed(1)+'cm to',m[1],m[2])}
const seg=(a,b)=>p=>{const d=b.map((v,i)=>v-a[i]),l=d.reduce((s,v)=>s+v*v,0),t=Math.max(0,Math.min(1,d.reduce((s,v,i)=>s+v*(p[i]-a[i]),0)/l));return Math.hypot(...a.map((v,i)=>v+d[i]*t-p[i]))-.0062};
const show=(n,a,b)=>{const m=near(seg(a,b),/Pulley/);console.log(n,(m[0]*100).toFixed(1),m[1],m[2])};
show('hanging rope',[1,1.2,1.14],P);
show('old rope to him 1',[.97,2.984,.6],[.4,2.86,-.03]);show('old rope to him 2',[.4,2.86,-.03],[.12,2.6,-.2]);
const T=[.1,2.52,-.16];const w=[T[0]-P[0],T[2]-P[2]],l=Math.hypot(...w),C=[P[0]+w[0]/l*.034,P[1],P[2]+w[1]/l*.034];
show('wheel',[C[0],C[1]-.036,C[2]],[C[0],C[1]+.05,C[2]]);show('arm',[1.42,3.008,C[2]],[C[0],3.008,C[2]]);
show('rope to him 1',[C[0],P[1]+.034,C[2]],T);show('rope to him 2',T,[.1,2.3,-.27]);
// the wall where the arm of the wheel starts
for(const phi of[70,75,77.5,80,84]){let m=9;const s=Math.sin(phi/57.29578),c=Math.cos(phi/57.29578);for(const p of pts)if(/^Bay$/.test(p[3])&&Math.abs(p[1]-3.0)<.02){const r=p[0]*s-(p[2]-1.366)*c,o=Math.abs(p[0]*c+(p[2]-1.366)*s);if(r>1.1&&o<.02&&r<m)m=r}console.log('wall',phi,m.toFixed(3),(m*s).toFixed(3),(1.366-m*c).toFixed(3))}
