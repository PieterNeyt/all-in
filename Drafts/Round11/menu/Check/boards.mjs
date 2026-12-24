// Where the boards of the signpost come in the picture: node boards.mjs <SignAway> <lift of the sign>
import fs from 'fs';
const t=fs.readFileSync(new URL('../../../../Assets/Scenes/Menu.unity',import.meta.url),'utf8').replace(/\r/g,'');
const docs=new Map(t.split(/^--- /m).slice(1).map(d=>[d.match(/&(\d+)/)[1],d]));
const real={};
for(const d of docs.values()){const n=d.match(/^GameObject:[\s\S]*\n  m_Name: (Eye|Signpost)\n/m);if(!n)continue;
  const p=docs.get(d.match(/component: \{fileID: (\d+)/)[1]).match(/m_LocalPosition: \{x: (.*), y: (.*), z: (.*)\}/).slice(1).map(Number);real[n[1]]=p;}
console.log('scene',real);
// ---- Land, as in Assets/Editor/Models/Land.cs, with the noise of Unity ----
const P=[151,160,137,91,90,15,131,13,201,95,96,53,194,233,7,225,140,36,103,30,69,142,8,99,37,240,21,10,23,190,6,148,247,120,234,75,0,26,197,62,94,252,219,203,117,35,11,32,57,177,33,88,237,149,56,87,174,20,125,136,171,168,68,175,74,165,71,134,139,48,27,166,77,146,158,231,83,111,229,122,60,211,133,230,220,105,92,41,55,46,245,40,244,102,143,54,65,25,63,161,1,216,80,73,209,76,132,187,208,89,18,169,200,196,135,130,116,188,159,86,164,100,109,198,173,186,3,64,52,217,226,250,124,123,5,202,38,147,118,126,255,82,85,212,207,206,59,227,47,16,58,17,182,189,28,42,223,183,170,213,119,248,152,2,44,154,163,70,221,153,101,155,167,43,172,9,129,22,39,253,19,98,108,110,79,113,224,232,178,185,112,104,218,246,97,228,251,34,242,193,238,210,144,12,191,179,162,241,81,51,145,235,249,14,239,107,49,192,214,31,181,199,106,157,184,84,204,176,115,121,50,45,127,4,150,254,138,236,205,93,222,114,67,29,24,72,243,141,128,195,78,66,215,61,156,180];
const p=i=>P[i&255],fade=t=>t*t*t*(t*(t*6-15)+10),lerp=(a,b,t)=>a+(b-a)*t,cl=t=>Math.min(1,Math.max(0,t));
const grad=(h,x,y)=>{h&=15;const u=h<8?x:y,v=h<4?y:h==12||h==14?x:0;return(h&1?-u:u)+(h&2?-v:v)};
const noise=(x,y)=>{x=Math.abs(x);y=Math.abs(y);const X=Math.floor(x),Y=Math.floor(y);x-=X;y-=Y;const u=fade(x),v=fade(y),A=p(X)+Y,B=p(X+1)+Y;
  return(lerp(lerp(grad(p(p(A)),x,y),grad(p(p(B)),x-1,y),u),lerp(grad(p(p(A+1)),x,y-1),grad(p(p(B+1)),x-1,y-1),u),v)+0.69)/1.483};
const bends=[[0,-500],[0,-460],[0,-400],[-4,-345],[-34,-297],[-30,-245],[18,-208],[62,-170],[48,-128],[-6,-116],[-60,-106],[-82,-76],[-54,-58],[-16,-66],[0,-52],[0,-40],[0,-25]];
const smooth=t=>t*t*(3-2*t);
function hills(x,z){const h=(cx,cz,a,s)=>a*Math.exp(-((x-cx)**2+(z-cz)**2)/(s*s));
  const rolling=noise(x*.012+40,z*.012+40)*11+noise(x*.05+9,z*.05+9)*2.2,sides=h(-215,-150,44,95)+h(235,-120,50,105)+h(-330,90,70,120)+h(320,140,78,130)+h(0,300,40,120)+h(160,-330,22,80)+h(-190,-390,26,90);
  return lerp(50,rolling+sides,smooth(cl((Math.hypot(x,z)-58)/117)))}
const fine=[];for(let i=0;i<bends.length-1;i++){const [a,b,c,d]=[bends[Math.max(i-1,0)],bends[i],bends[i+1],bends[Math.min(i+2,bends.length-1)]];
  for(let k=0;k<60;k++){const t=k/60;fine.push([0,1].map(j=>.5*(2*b[j]+(c[j]-a[j])*t+(2*a[j]-5*b[j]+4*c[j]-d[j])*t*t+(3*b[j]-a[j]-3*c[j]+d[j])*t*t*t)))}}
fine.push(bends.at(-1));const even=[fine[0]];
for(const q of fine)for(;;){const l=even.at(-1),d=Math.hypot(q[0]-l[0],q[1]-l[1]);if(d<2)break;even.push([l[0]+(q[0]-l[0])*2/d,l[1]+(q[1]-l[1])*2/d])}
const road=even.map((e,i)=>{let s=0,w=0;for(let k=-34;k<=34;k++){const n=even[Math.min(even.length-1,Math.max(0,i+k))],a=35-Math.abs(k);s+=hills(...n)*a;w+=a}return[e[0],s/w,e[1]]});
const toRoad=(x,z)=>{let b=1e9,h=0;for(const r of road){const d=(r[0]-x)**2+(r[2]-z)**2;if(d<b){b=d;h=r[1]}}return[Math.sqrt(b),h]};
const height=(x,z)=>{const[d,h]=toRoad(x,z);return lerp(h-.25,hills(x,z),smooth(cl((d-8.5)/15.5)))};
// ---- The picture ----
const R=Math.PI/180,away=+process.argv[2]||7,lift=+process.argv[3]||0,turn=-32,eye=[0,height(0,-70)+2.3,-70];
const sx=Math.sin(turn*R)*away,sz=-70+Math.cos(turn*R)*away,sy=height(sx,sz)+lift;
console.log('counted eye',eye,'sign',[sx,sy,sz],'to the road',toRoad(sx,sz)[0]);
function see(v,yaw,pitch,ex,ey){ // v in the sign; pitch up
  const a=(turn+6)*R,w=[sx+v[0]*Math.cos(a)+v[2]*Math.sin(a),sy+v[1],sz-v[0]*Math.sin(a)+v[2]*Math.cos(a)];
  let d=[w[0]-eye[0],w[1]-eye[1],w[2]-eye[2]];const c=Math.cos(yaw*R),s=Math.sin(yaw*R);
  d=[d[0]*c-d[2]*s,d[1],d[0]*s+d[2]*c];const C=Math.cos(pitch*R),S=Math.sin(pitch*R);
  d=[d[0]-ex,d[1]*C-d[2]*S-ey,d[1]*S+d[2]*C];const f=Math.tan(25*R);return[d[0]/d[2]/f,d[1]/d[2]/f]}
const px=([x,y])=>`${(960+x*540).toFixed(0)},${(540-y*540).toFixed(0)}`;
const at=(n,v)=>console.log(n.padEnd(22),'in 1920x1080',px(see(v,-13,9,0,0)));
at('top board left',[-1.62,4.1,0]);at('CONTINUE left middle',[-1.45,2.46,-.1]);
for(const i of[0,3,4,5])at('board '+i+' lower left',[-1.45,2.46-i*.335-.135,-.135]);
at('foot of the post',[1.32,0,.07]);at('lantern',[-2.45,3.2,-.75]);
// Worst while it breathes and with the chosen board forward.
let low=9,left=9;for(const yaw of[-13.4,-12.6])for(const pitch of[8.6,9.4])for(const ex of[-.07,.07])for(const ey of[-.07,.07])for(const x of[-1.52,1.52])for(const z of[-.135,-.275]){
  const q=see([x,2.46-5*.335-.17,z],yaw,pitch,ex,ey);low=Math.min(low,q[1]);left=Math.min(left,q[0])}
console.log('worst of QUIT: from below',((low+1)*50).toFixed(1)+'% of the height');
for(const[n,a]of[['16:9 / 1280x720',16/9],['16:10',1.6],['21:9',21/9]])console.log(n,'from the left',((left/a+1)*50).toFixed(1)+'% of the width');
