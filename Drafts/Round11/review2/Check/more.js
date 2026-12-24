// Two questions with the numbers of scene.js: the hall right behind a door of the room itself, and which rooms stand where somebody walks out of the front door. node more.js
const fs=require('fs'),path=require('path');eval(fs.readFileSync(path.join(__dirname,'intheway.js'),'utf8').split('let n=0;')[0].replace(/const /g,'var '));
R[1]={n:'Bedroom',c:[0,0],e:[6,5],p:[[-6,-.55,-90],[6,-.55,90],[.5,-5,180]]};R[12]={n:'Dining hall',c:[0,0],e:[9,16],p:[[-9,-7.8,-90],[9,5.4,90],[0,-16,180]]};
const O={t:0,at:[0,0]};let n=0;
for(const here of[2,3,5,6,9])for(const up of[2,3]){const box=size(0,join(O,here,2,0,up));for(const port of[0,1]){const p=R[here].p[port],o=T([0,.62],p[2]),x=Math.abs(Math.sin(p[2]*Math.PI/180))>.5;
 if(hit(box,{c:[p[0]+o[0],p[1]+o[1]],e:x?[.6,1.3]:[1.3,.6]})){n++;console.log('in',R[here].n,'hall port',up,'stands in the way of door',port)}}}
console.log(n,'cases right behind a door');
// Outside the front door: x -1.2..1.2, z -4..-0.5, in the hall.
const out={c:[0,-2.2],e:[1.2,1.7]};n=0;
const see=(r,pl,w)=>{if(hit(size(r,pl),out)){n++;console.log(w,R[r].n,JSON.stringify(size(r,pl)))}};
see(1,join(O,0,0,1,2),'left');see(12,join(O,0,1,12,2),'right');
for(const up of[2,3])for(const g of[2,3,5,6,9]){const a=join(O,0,up,g,2);see(g,a,'up'+up);for(const s of[0,1])for(const r of[2,3,5,6,9])if(r!=g)see(r,join(a,g,s,r,1-s),'up'+up+' '+R[g].n+' door '+s)}
console.log(n,'rooms over the porch');
