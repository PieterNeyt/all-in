// First two nights: his middle inside something, real drags to the nearest door, and dropped loot in walls. node Check/night.js [after 15 2]
const W=require('./walk.js'),B=require('./boxes.js'),{deep,hit,sub,dot}=W,after=process.argv.includes('after');
let seed=11;const rnd=()=>(seed=seed*16807%2147483647)/2147483647;
const flat=v=>{const l=Math.hypot(v[0],v[2])||1;return[v[0]/l,0,v[2]/l]},rot=(v,d)=>{const s=Math.sin(d*Math.PI/180),c=Math.cos(d*Math.PI/180);return[v[0]*c+v[2]*s,0,-v[0]*s+v[2]*c]};
for(const room of['Hall','Arched corridor','Chair room','Portrait gallery','Crypt']){const{g,still,ports,outs}=W.rooms[room];
 const walls=still.filter(b=>!b.chain.includes('/Floor'));
 const tall=b=>2*[b.X,b.Y,b.Z].reduce((s,ax,i)=>s+Math.abs(ax[1])*b.half[i],0);
 const move=(at,way,f)=>{for(const c of way)for(;;){const d=sub(c,at),l=Math.hypot(d[0],d[2]);if(l<1e-4){at=[...c];break}const st=Math.min(.06,l),nx=at.map((v,k)=>k===1?v:v+d[k]/l*st),s=g.at(nx,0);nx[1]=s>=0?g.spots[s][2]:nx[1];at=st===l?[...c]:nx;f(at);if(st===l)break}return at};
 const pick=()=>{for(;;){const s=Math.floor(rnd()*g.spots.length);if(g.clear[s]>=.3)return g.place(s)}};
 let n=0,inside=0;const what={};let at=pick();
 const hides=W.all.filter(r=>r.kind==='HidePlace'&&r.chain.startsWith('/'+room+'/')).map(h=>{const f=B.put(h.m,[0,0,.85]);return[f[0],f[1]-W.rooms[room].y0,f[2]]});
 for(let i=0;i<200;i++){const to=i%2&&hides.length?hides[Math.floor(rnd()*hides.length)]:pick(),w=g.route(at,to);if(!w)continue;at=move(at,w,p=>{n++;let any=false;for(const b of still)for(let h=.45;h<2;h+=.25)if(deep(b,[p[0],p[1]+h,p[2]],0)>.005){any=true;const k=b.chain.split('/').slice(2).join('/');what[k]=(what[k]||0)+1;break}if(any)inside++})}
 // drags
 let dn=0,db=0,drags=0,hitDrags=0;
 for(let i=0;i<150;i++){const a=pick();let best=null,len=1e9;ports.forEach((p,k)=>{const to=p.map((v,j)=>v-outs[k][j]*1.1),w=g.route(a,to);if(!w)return;let l=0,q=a;for(const c of w){l+=Math.hypot(c[0]-q[0],c[2]-q[2]);q=c}if(l<len){len=l;best=w}});if(!best)continue;
  let head=a.map((v,k)=>v+(k===0?1:0)),first=true,had=false,left=2.4*5.5;const reach=2;drags++;
  move(a,best,p=>{if((left-=.06)<0)return;const near=still.filter(b=>{const d=sub(b.p,p),r=Math.hypot(...b.half)+3;return dot(d,d)<r*r});
   const free=(w,most,h)=>{for(const b of near){if(tall(b)<=h)continue;const t=hit(b,[p[0],p[1]+.44,p[2]],w,most+.25);if(t!==null)most=Math.min(most,t-.25)}return Math.max(most,.25)};
   const o=sub(head,p),al=Math.hypot(o[0],o[2]);let w=flat(o),want=first?reach:Math.min(al,reach),far=Math.min(want,free(w,want,2));first=false;
   if(after)for(let k=0;k<=30;k++){const q=rot(w,(k%2?-1:1)*Math.floor((k+1)/2)*2);if(free(q,want,0)<want)continue;w=q;far=want;break}
   head=p.map((v,k)=>v+w[k]*far);dn++;if(near.some(b=>{if(/Slope|Step|Stair foot|Floor/.test(b.chain))return false;for(let t=0;t<=.75;t+=.125)if(deep(b,[head[0]-w[0]*t,head[1]+.2,head[2]-w[2]*t],.1)>.08)return true})){db++;had=true}});if(had)hitDrags++}
 // loot of whoever is caught: half 18 cm wide, middle 20 cm high
 let ln=0,lb=0;const ray=(p,w,far)=>{let t=null,bb;for(const b of walls){const h=hit(b,p,w,far);if(h!==null&&(t===null||h<t)){t=h;bb=b}}return t===null?null:{t,b:bb,p:p.map((v,k)=>v+w[k]*t)}};
 const normal=h=>{let m=1e9,r;const d=sub(h.p,h.b.p);[[h.b.X,0],[h.b.Y,1],[h.b.Z,2]].forEach(([ax,i])=>{const e=Math.abs(h.b.half[i]-Math.abs(dot(d,ax)));if(e<m){m=e;r=ax.map(v=>v*Math.sign(dot(d,ax)))}});return flat(r)};
 for(let i=0;i<4000&&ln<1600;i++){const s=Math.floor(rnd()*g.spots.length);if(g.clear[s]<=0)continue;let c=g.place(s);c=[c[0]+(rnd()-.5)*.25,c[1],c[2]+(rnd()-.5)*.25];if(walls.some(b=>[.3,.8,1.3].some(h=>deep(b,[c[0],c[1]+h,c[2]],.22)>0)))continue;
  if(after)for(let k=0;k<8;k++){const m=[c[0],c[1]+.3,c[2]],h=ray(m,rot([0,0,1],k*45),.55);if(!h)continue;const q=normal(h);const add=Math.max(0,.55-dot(sub(m,h.p),q));c=c.map((v,j)=>v+q[j]*add)}
  const turn=rnd()*360;for(let k=0;k<4;k++){const w=rot([0,0,1],turn+k*90),l=[c[0]+w[0]*.25,c[1]+.2,c[2]+w[2]*.25];ln++;if(walls.some(b=>deep(b,l,.18)>.05))lb++}}
 console.log(room.padEnd(17),'middle inside',(100*inside/n).toFixed(2)+'%',JSON.stringify(what).slice(0,200),'| drags that go through something',hitDrags+'/'+drags,'steps',(100*db/dn).toFixed(1)+'% | dropped loot >5 cm in',(100*lb/ln).toFixed(0)+'%');}
