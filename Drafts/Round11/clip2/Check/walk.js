// The hunter over his real ways past every solid box of the room, and whoever he drags behind him.
const B=require('./boxes.js'),G=require('./ground.js'),all=B.night(),{turn}=B;
const Out={Hall:['Left','Right','UpperLeft','UpperRight']},THIN=+process.argv[5]||.125,fix=process.argv.includes('after');
const sub=(a,b)=>a.map((v,i)=>v-b[i]),dot=(a,b)=>a[0]*b[0]+a[1]*b[1]+a[2]*b[2];
const deep=(b,p,r)=>{const d=sub(p,b.p);const l=[b.X,b.Y,b.Z].map((a,i)=>b.half[i]+r-Math.abs(dot(d,a)));return Math.min(...l)};
const hit=(b,a,w,far)=>{let t0=0,t1=far;const s=sub(a,b.p);for(const[ax,h]of[[b.X,b.half[0]],[b.Y,b.half[1]],[b.Z,b.half[2]]]){const p=dot(s,ax),v=dot(w,ax);if(Math.abs(v)<1e-6){if(Math.abs(p)>h)return null;continue}t0=Math.max(t0,Math.min((-h-p)/v,(h-p)/v));t1=Math.min(t1,Math.max((-h-p)/v,(h-p)/v))}return t0<=t1&&t0>0?t0:null};
module.exports={all,deep,hit,sub,dot,rooms:{},port:(r,n)=>{const c=all.filter(x=>x.kind==='node'&&x.chain.startsWith('/'+r+'/')&&x.chain.endsWith('/'+n)&&x.chain.split('/').length<=4);if(c.length!==1)throw new Error(r+' '+n+' '+c.map(x=>x.chain));return c[0].m}};
let seed=1;const rnd=()=>(seed=seed*16807%2147483647)/2147483647;
for(const room of['Hall','Bedroom','Arched corridor','Chair room','Portrait gallery','Crypt','Library','BathHouse','Dining hall']){
 const y0=all.find(r=>r.kind==='Room'&&r.chain==='/'+room).m.p[1];
 const mine=all.filter(r=>r.kind==='box'&&r.chain.startsWith('/'+room+'/')&&!r.trigger&&r.on).map(b=>({...b,p:[b.p[0],b.p[1]-y0,b.p[2]],X:turn(b.q,[1,0,0]),Y:turn(b.q,[0,1,0]),Z:turn(b.q,[0,0,1])}));
 const isDoor=b=>all.some(r=>r.kind==='Door'&&b.chain.startsWith(r.chain+'/'));
 const still=mine.filter(b=>!isDoor(b)),ground=still.filter(b=>room==='Hall'||b.chain.startsWith('/'+room+'/Solid'));
 const ports=[],outs=[];for(const n of Out[room]||(room==='Crypt'?['Previous','Next']:['Previous','Next','Hall'])){
  const t=module.exports.port(room,n);ports.push([t.p[0],t.p[1]-y0,t.p[2]]);outs.push(turn(t.q,[0,0,1]))}
 let g;try{g=new G(fix?ground.map(b=>({...b,half:b.half.map((h,i)=>Math.abs([b.X,b.Y,b.Z][i][1])<.5?Math.max(h,THIN):h)})):ground,ports,outs)}catch(e){console.log(room,e.message);continue}
 module.exports.rooms[room]={g,still,mine,ports,outs,y0};
}
