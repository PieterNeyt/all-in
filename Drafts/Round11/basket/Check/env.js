// The bedroom around the basket as points every 12 mm, seen from Gerald's stall (his origin, his axes).
const S=require('./scene');
const s=S.scene(S.A+'/Scenes/Night.unity'),g=s.find('Gerald');
const inv=v=>S.turn([-g.q[0],-g.q[1],-g.q[2],g.q[3]],v.map((x,i)=>x-g.p[i]));
const STEP=0.012,pts=[],seen=new Set();
for(const x of s){
  if(!x.on||/Gerald basket|\/Shadow/.test(x.at+x.name)||!/^\/Bedroom\//.test(x.at+'/'))continue;
  const P=x.mesh.p.map(p=>inv(S.put(x.m,p))),t=x.mesh.tris,name=x.name.replace('loose/','');
  const add=(a,b,c)=>{
    for(const[k,l,h]of[[0,.2,1.9],[1,.2,3.2],[2,-.2,1.9]])if(Math.max(a[k],b[k],c[k])<l||Math.min(a[k],b[k],c[k])>h)return;
    const d=(p,q)=>Math.hypot(p[0]-q[0],p[1]-q[1],p[2]-q[2]),l=Math.max(d(a,b),d(a,c),d(b,c));
    if(l>.5){const m=(p,q)=>p.map((v,i)=>(v+q[i])/2),ab=m(a,b),bc=m(b,c),ca=m(c,a);add(a,ab,ca);add(ab,b,bc);add(ca,bc,c);add(ab,bc,ca);return}
    const n=Math.ceil(l/STEP)||1;
    for(let u=0;u<=n;u++)for(let v=0;v<=n-u;v++){const w=n-u-v,p=[0,1,2].map(k=>(a[k]*u+b[k]*v+c[k]*w)/n),k=Math.round(p[0]*120)*1e6+Math.round(p[1]*120)*1e3+Math.round(p[2]*120)+200;if(!seen.has(k)){seen.add(k);pts.push([...p,name])}}
  };
  for(let i=0;i+2<t.length;i+=3)add(P[t[i]],P[t[i+1]],P[t[i+2]]);
}
const Wide=y=>.165+.055*Math.sin(Math.min(1,Math.max(0,y/.24))*1.9);
const B=S.parts(S.A+'/Models/Gerald basket.prefab');
module.exports={S,s,pts,Wide,inv,basket:B.find(x=>/Basket$/.test(x.name)).mesh,rope:B.find(x=>/Rope$/.test(x.name)).mesh};
