// Loot in the basket: how far it comes through the woven side, through the three ropes and into the piece below it. Before and after.
const S=require('./scene'),all=require('./loot');
const Wide=y=>.165+.055*Math.sin(Math.min(1,Math.max(0,y/.24))*1.9);
const fine=l=>l.pts??=(()=>{const out=[];for(const x of l.L){const P=x.mesh.p.map(p=>S.put(x.m,p)),t=x.mesh.tris;for(let i=0;i<t.length;i+=3){const a=P[t[i]],b=P[t[i+1]],c=P[t[i+2]],d=(p,q)=>Math.hypot(p[0]-q[0],p[1]-q[1],p[2]-q[2]),n=Math.min(30,Math.ceil(Math.max(d(a,b),d(b,c),d(a,c))/.012));for(let u=0;u<=n;u++)for(let v=0;v<=n-u;v++){const w=n-u-v;out.push([0,1,2].map(k=>(a[k]*u+b[k]*v+c[k]*w)/n))}}}return out})();
const yaw=(p,a)=>S.turn([0,Math.sin(a/114.59156),0,Math.cos(a/114.59156)],p);
const cone=y=>y<.235?9:y<.43?.21+(y-.235)/.195*(.13-.21):y<.6?.13*(1-(y-.43)/.17):0;
// pts in the basket -> [side, ropes, top]
function out(pts){let side=0,rope=0,top=0,floor=0;for(const p of pts){const r=Math.hypot(p[0],p[2]),y=p[1];top=Math.max(top,y);floor=Math.max(floor,.008-y);if(y<.262)side=Math.max(side,r-(Wide(y)-.018));
 else;for(const a of[30,150,270]){const s=Math.sin(a/57.29578),c=Math.cos(a/57.29578),far=p[0]*s+p[2]*c,off=Math.abs(p[0]*c-p[2]*s);if(far>0&&off<.007&&y>.235&&y<.6)rope=Math.max(rope,far-(cone(y)-.0062))}}return[side,rope,top,floor]}
// as the game does it now
const old=(l,n)=>{const s=l.wrong.map(q=>q[1]-q[0]),big=Math.min(1,.34/Math.max(s[0],s[1]*.6,s[2]));const o=yaw([0,0,n?.07:0],n*137),t=n?14:0;
 return fine(l).map(p=>{let q=p.map(x=>x*big);q=S.turn([0,0,Math.sin(t/114.59156),Math.cos(t/114.59156)],q);q=yaw(q,n*80);return[q[0]+o[0],q[1]+.02+.05*n,q[2]+o[2]]})};
function make(ROOM,HIGH,FLOOR,BASE){return things=>{const H=things.map(l=>{const e=l.b.map(q=>q[1]-q[0]);const big=Math.min(1,ROOM/Math.hypot(e[0]/2,e[2]/2));return{l,big,h:e[1]*big}});const k=Math.min(1,HIGH/H.reduce((a,x)=>a+x.h,0));let y=FLOOR;
 return H.map((x,i)=>{const b=x.l.b,at=y;y+=x.h*k;return{k:x.big*k,lo:at,hi:y,pts:fine(x.l).map(p=>{const q=yaw([(p[0]-(b[0][0]+b[0][1])/2)*x.big*k,(p[1]-b[1][0])*x.big*k,(p[2]-(b[2][0]+b[2][1])/2)*x.big*k],BASE+i*120);return[q[0],q[1]+at,q[2]]})}})}}
module.exports={make,out,old,all};
if(require.main===module){
 const cm=x=>(Math.max(0,x)*100).toFixed(1).padStart(5);
 for(const[R,Hh,b]of[[.15,.4,90],[.16,.4,90],[.17,.4,90],[.16,.36,90],[.16,.4,0],[.16,.4,60]]){const m=make(R,Hh,.012,b);const w=all.map(l=>out(m([l])[0].pts));console.log('try',R,Hh,b,'worst side',cm(Math.max(...w.map(x=>x[0]))),'rope',cm(Math.max(...w.map(x=>x[1]))),all.filter((l,i)=>w[i][1]>.002).map(l=>l.n).join(','))}
 const m=make(.16,.4,.012,90);console.log('thing                side  rope | scale     after: side rope | scale');
 for(const l of all){const s=l.wrong.map(q=>q[1]-q[0]),o=out(old(l,0)),a=m([l])[0],n=out(a.pts);console.log(l.n.padEnd(20),cm(o[0]),cm(o[1]),'|',Math.min(1,.34/Math.max(s[0],s[1]*.6,s[2])).toFixed(2),'top',o[2].toFixed(2),'  after',cm(n[0]),cm(n[1]),'|',a.k.toFixed(2),'top',n[2].toFixed(2))}
}
