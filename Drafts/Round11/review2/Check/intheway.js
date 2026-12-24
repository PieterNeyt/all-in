// HousePlan in the numbers of scene.js: can the great hall stand in the way of an open door, for whom and with which doors open? node intheway.js
const R={0:{c:[0,13.5],e:[13.5,14],p:[[-13.5,8,-90],[13.5,8,90],[-5.5,27.5,0],[5.5,27.5,0]]},
3:{n:'Library',c:[0,0],e:[9,9],p:[[-9,0,-90],[9,0,90],[0,-9,180]]},5:{n:'BathHouse',c:[0,0],e:[8,6],p:[[-8,-1.5,-90],[8,1.5,90],[-1.88,-6,180]]},
2:{n:'Arched corridor',c:[0,0],e:[2.5,10],p:[[0,-10,180],[0,10,0],[-2.5,0,-90]]},6:{n:'Chair room',c:[0,0],e:[7,8],p:[[-7,-4.6,-90],[7,-4.6,90],[-1.5,-8,180]]},9:{n:'Portrait gallery',c:[0,0],e:[4,12],p:[[0,-12,180],[0,12,0],[-4,0,-90]]}};
const T=([x,z],a)=>{const s=Math.sin(a*Math.PI/180),c=Math.cos(a*Math.PI/180);return[x*c+z*s,z*c-x*s]};
const join=(f,fr,port,room,own)=>{const to=R[fr].p[port],i=R[room].p[own],turn=f.t+to[2]+180-i[2],a=T(to,f.t),b=T(i,turn);return{t:turn,at:[f.at[0]+a[0]-b[0],f.at[1]+a[1]-b[1]]}};
const size=(r,pl)=>{const c=T(R[r].c,pl.t),e=R[r].e,x=Math.abs(Math.sin(pl.t*Math.PI/180))>.5;return{c:[pl.at[0]+c[0],pl.at[1]+c[1]],e:x?[e[1],e[0]]:e}};
const hit=(a,b,m=0)=>[0,1].every(i=>Math.abs(a.c[i]-b.c[i])<=a.e[i]+b.e[i]-m);
let n=0;for(const here of[2,3,5,6,9])for(const gate of[2,3,5,6,9])if(gate!=here)for(const side of[0,1])for(const up of[2,3]){
 const g=join({t:0,at:[0,0]},here,side,gate,1-side),h=join(g,gate,2,0,up),box=size(0,h);
 if(hit(box,size(here,{t:0,at:[0,0]}),.3))continue;
 for(const port of[0,1,2])if(port!=side){const p=R[here].p[port],o=T([0,.62],p[2]),x=Math.abs(Math.sin(p[2]*Math.PI/180))>.5;
  if(hit(box,{c:[p[0]+o[0],p[1]+o[1]],e:x?[.6,1.3]:[1.3,.6]})){n++;console.log('in',R[here].n,'door',side,'open to',R[gate].n,'whose hall door is open; the hall stands in the way of door',port)}}}
console.log(n,'cases');
