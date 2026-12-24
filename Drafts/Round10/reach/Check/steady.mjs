// Does the line jump between things while somebody stands and the hand trembles (up to 3 degrees)? OUT as for reach.mjs.
import fs from 'fs';
let s=fs.readFileSync(new URL('./reach.mjs',import.meta.url),'utf8');
// The same rule, with the last thing keeping its lead as in TouchRules.Stays.
s=s.replace("const off=offOf(q,eye,f,yaw,pitch);if(off>RULE.Wide||off>=least)continue;","const off=offOf(q,eye,f,yaw,pitch)-(b.use===globalThis.last?globalThis.stays:0);if(off>=Math.min(RULE.Wide,least))continue;").replace("if((process.argv[1]||'').endsWith('reach.mjs'))","export {newAim,look,ahead,BODIES,load,sub};if(false)");
const name=new URL('./steady.tmp.mjs',import.meta.url);fs.writeFileSync(name,s);
const R=await import(name.href);fs.unlinkSync(name);
let seed=7;const rnd=()=>(seed=seed*16807%2147483647)/2147483647,D=Math.PI/180;
const TYPES=new Set(['Bell','Door','ShutDoor','Loose','LiftRug','KnockDoor','DinnerThing','Handle','Guestbook']);
for(const [scene,room,pool] of [['Hall','Hall','Castle.unity Hall'],['Castle','Library','Castle.unity Library'],['Castle','Bedroom','Castle.unity Bedroom'],['Castle','Clock room','Castle.unity Clock room'],['Dinner','Dining hall','Dinner.unity Dining hall']])for(const kind of ['thin','big']){
  const S=R.load(`Scenes/${scene}.unity`),at=S.rooms[room].p,extra=(R.NEW[room]||[]).map(e=>({q:{x:0,y:0,z:0,w:1},...e,use:e.title}));
  const all=S.out.filter(c=>c.active&&!c.trig&&c.type==='box'&&c.layer!==2).map(c=>{const m=c.monos.find(m=>TYPES.has(m.type)&&!/(Library|Clock)Game$/.test(m.owner||''));return{...c,p:R.sub(c.p,at),leaf:!!m&&/Door$/.test(m.type)&&m.type!=='KnockDoor',use:m?m.b+c.path.replace(/\/Leaf [LR]$/,''):null}}).concat(extra).filter(c=>Math.abs(c.p.y)<40);
  const spots=JSON.parse(fs.readFileSync(`${process.env.OUT}/${pool} ${kind}.json`)),k=R.BODIES[kind],res={};
  for(const stays of [0,5]){seed=7;globalThis.stays=stays;let n=0,jumps=0,twos=0;
    for(let i=0;i<6000&&n<400;i++){const [x,y,z]=spots[Math.floor(rnd()*spots.length)],eye={x,y:y+k.eye,z},yaw=rnd()*2*Math.PI,pt=(rnd()*50-35)*D,near=all.filter(c=>Math.hypot(c.p.x-x,c.p.z-z)<6);globalThis.last=null;
      let was=R.newAim(near,eye,R.ahead(yaw,pt),y,k,yaw,pt);if(!was)continue;n++;let jumped=0;
      for(let t=0;t<12;t++){globalThis.last=was;const a=yaw+(rnd()*6-3)*D,c=pt+(rnd()*6-3)*D,now=R.newAim(near,eye,R.ahead(a,c),y,k,a,c);if(now&&now!==was)jumped++;was=now||was}
      if(jumped)jumps++;if(jumped>1)twos++}
    res[stays]=`${(100*jumps/n).toFixed(1)}% changed, ${(100*twos/n).toFixed(1)}% more than once (${n} looks)`}
  console.log(`${room}, ${kind}: without lead ${res[0]}; with ${res[5]}`)}
