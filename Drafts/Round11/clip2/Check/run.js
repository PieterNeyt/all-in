const W=require('./walk.js'),{deep,hit,sub}=W;
let seed=7;const rnd=()=>(seed=seed*16807%2147483647)/2147483647;
const TURNS=+process.argv[3]||45,STEP=+process.argv[4]||2,after=process.argv.includes('after');
const flat=v=>{const l=Math.hypot(v[0],v[2])||1;return[v[0]/l,0,v[2]/l]};
const rot=(v,d)=>{const s=Math.sin(d*Math.PI/180),c=Math.cos(d*Math.PI/180);return[v[0]*c+v[2]*s,0,-v[0]*s+v[2]*c]};
for(const room in W.rooms){const{g,still,ports,outs,y0}=W.rooms[room];
 const inn=ports.map((p,i)=>p.map((v,k)=>v-outs[i][k]*1.1));
 const hides=W.all.filter(r=>r.kind==='HidePlace'&&r.chain.startsWith('/'+room+'/')).map(h=>{const f=require('./boxes.js').put(h.m,[0,0,.85]);return[f[0],f[1]-y0,f[2]]});
 const goals=[...inn,...hides];for(let n=0;n<120;){const s=Math.floor(rnd()*g.spots.length);if(g.clear[s]>=.4){goals.push(g.place(s));n++}}
 const jumps=[],num={},where={},worst={},drag={};let steps=0,bad=0,lost=0,dSteps=0,dBad=0;
 let at=[...inn[0]],head=null;
 for(let r=0;r<130;r++){const to=r<inn.length+hides.length?goals[r]:goals[Math.floor(rnd()*goals.length)];if(g.at(to,.3)<0){if(r<goals.length&&r<inn.length+hides.length)console.log('  goal not on ground',room,r>=inn.length?'hide':'port',to.map(v=>v.toFixed(2)).join());continue}
  const way=g.route(at,to);if(!way){lost++;continue}
  for(const c of way){for(;;){const d=sub(c,at),f=Math.hypot(d[0],d[2]);const st=Math.min(.08,f);if(f<1e-4){at=[...c];break}
   const nx=at.map((v,k)=>k===1?v:v+d[k]/f*st);const s=g.at(nx,0);nx[1]=s>=0?g.spots[s][2]:nx[1];at=nx;if(st===f)at=[...c];
   steps++;let any=false;for(const b of still){const q=sub(b.p,at),R=Math.hypot(...b.half)+2.3;if(q[0]*q[0]+q[1]*q[1]+q[2]*q[2]>R*R)continue;let m=-1;for(let h=.45;h<=2.0;h+=.15)m=Math.max(m,deep(b,[at[0],at[1]+h,at[2]],.2));if(m>.03){any=true;const k=b.chain.split('/').slice(2).join('/')+'@'+b.p.map(v=>v.toFixed(1));if(m>(worst[k]||0)){worst[k]=m;where[k]=at.map(v=>v.toFixed(2)).join()}}}if(any)bad++;
   // dragged
   const reach=2.0,old=head;if(!head||Math.hypot(head[0]-at[0],head[2]-at[2])>4)head=at.map((v,k)=>k===1?v:v+(k===0?reach:0));
   let a=sub(head,at),al=Math.hypot(a[0],a[2]),w=al<1e-6?[1,0,0]:flat(a);
   const near=still.filter(b=>{const d=sub(b.p,at),r=Math.hypot(...b.half)+3;return d[0]*d[0]+d[1]*d[1]+d[2]*d[2]<r*r});const free=(w,most,low)=>{const o=[at[0],at[1]+.44,at[2]];for(const b of near){if(!low&&2*[b.X,b.Y,b.Z].reduce((s,ax,i)=>s+Math.abs(ax[1])*b.half[i],0)<=2)continue;const t=hit(b,o,w,most+.25);if(t!==null)most=Math.min(most,t-.25)}return Math.max(most,.25)};
   if(!after){head=at.map((v,k)=>v+w[k]*Math.min(al,free(w,reach,false)))}
   else{const want=Math.min(al,reach);let best=null;for(let i=0;i<=TURNS&&!best;i++)for(const s of i?[1,-1]:[1]){const q=rot(w,s*i*STEP);if(!best&&free(q,want,true)>=want-.001)best=q}const bf=best?want:Math.min(want,free(w,want,false));best??=w;head=at.map((v,k)=>v+best[k]*bf);w=best}
   head[1]=at[1];if(old){const j=Math.hypot(head[0]-old[0],head[2]-old[2]);jumps.push(j)}dSteps++;let db=false;const L=Math.hypot(head[0]-at[0],head[2]-at[2]);for(const b of near){let m=-1;for(let t=0;t<=.75;t+=.125)m=Math.max(m,deep(b,[head[0]-w[0]*t,head[1]+.2,head[2]-w[2]*t],.1));if(m>.08){db=true;num[b.chain.split('/')[2]+'/'+(b.chain.split('/')[3]||'')]=(num[b.chain.split('/')[2]+'/'+(b.chain.split('/')[3]||'')]||0)+1;const k=b.chain.split('/').slice(2).join('/')+'@'+b.p.map(v=>v.toFixed(1));drag[k]=Math.max(drag[k]||0,m)}}if(db)dBad++;drag.short=(drag.short||0)+(L<1.2?1:0)
   if(st===f)break}}}
 const top=o=>Object.entries(o).filter(e=>e[0]!=='short').sort((a,b)=>b[1]-a[1]).slice(0,9).map(e=>e[0]+' '+(e[1]*100).toFixed(0)+(o===worst?' at '+where[e[0]]:'')).join(' | ');
 console.log(room,'steps',steps,'demon in',(100*bad/steps).toFixed(1)+'%','no way',lost,'\n  ',top(worst),'\n   dragged in',(100*dBad/dSteps).toFixed(1)+'%','short',(100*drag.short/dSteps).toFixed(1)+'%\n  ',top(drag),'\n   jumps >.3 m',(100*jumps.filter(j=>j>.3).length/jumps.length).toFixed(2)+'% worst',Math.max(...jumps).toFixed(2),'\n   most often',Object.entries(num).sort((a,b)=>b[1]-a[1]).slice(0,8).map(e=>e[0]+' '+(100*e[1]/dSteps).toFixed(1)+'%').join(' | '));
}
// People put side by side
const b0=W.all.filter(r=>r.kind==='node'&&/Stare from|Beside the bed|\/Start$|Head \d/.test(r.chain));
for(const n of b0){const room=n.chain.split('/')[1],R=W.rooms[room];if(!R)continue;const p=[n.m.p[0],n.m.p[1]-R.y0,n.m.p[2]];const in_=[];for(const b of R.mine){let m=-1;for(let h=.35;h<1.7;h+=.2)m=Math.max(m,deep(b,[p[0],p[1]+h,p[2]],.3));if(m>0)in_.push(b.chain.split('/').slice(2).join('/')+' '+(m*100).toFixed(0))}console.log(n.chain,p.map(v=>v.toFixed(2)).join(),in_.join(' | '))}
