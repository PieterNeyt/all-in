// JsonUtility writes a float as the double it is.
const f=x=>Math.fround(x), r=(a,b)=>f(a+(b-a)*Math.random());
const spot=()=>({Room:1+Math.floor(Math.random()*12),At:{x:r(-6,6),y:r(0,1.5),z:r(-9,9)},Turn:r(0,360)});
const thing=(i,b)=>({Id:i,What:7,Body:b,Slot:b<0?0:1,At:spot(),Place:b<0?12:0,HasFallen:false,Plays:0});
const bags=n=>({Things:Array.from({length:n},(_,i)=>thing(i+1,i<8?i%4:-1)),Chosen:[0,1,0,2],Open:Array.from({length:12},(_,i)=>100*i+7),Last:n,Seed:123456789});
const hunter={Mood:2,At:spot(),Prey:-1,Scared:0.0,Dazed:0.0,Hidden:[-1,-1,-1,-1],Before:-1,IsOpening:false};
const wire=o=>JSON.stringify(o).length*2+4;
const pk=n=>n+Math.ceil(n/1380)*(28+30);   // UDP/IP, UTP and batch heads
import zlib from 'zlib';
for(const n of [50,70]){const s=JSON.stringify(bags(n));console.log('bags',n,'chars',s.length,'one guest',pk(wire(bags(n))),'three',3*pk(wire(bags(n))),'one byte x3',3*pk(s.length+4),'deflate x3',3*pk(zlib.deflateRawSync(s,{level:1}).length))}
const h=wire(hunter);console.log('hunter',h,'B; /s to three',3*20*(h+40));
const body=64+14,voice=165+4+14; // payload with the head of the rpc
const head=28+10+20; // UDP/IP, UTP, batch
for(const k of [2,3,4]){const o=k-1; // the host sends to each of k-1 guests the bodies and voices of all others
 const b=o*o*20*body, v=o*o*50*voice, p=o*(50*o+20)*head, q=o*50*head; console.log(k,'players: bodies',b,'voices',v,'heads at most',p,'least',q,'hunter',o*20*(h+40),'sum KB/s',((b+v+p+o*20*(h+40))/1000).toFixed(0),'Mbit/s',((b+v+p+o*20*(h+40))*8/1e6).toFixed(2),'silent',((b+o*20*(h+40+head))*8/1e6).toFixed(2))}
