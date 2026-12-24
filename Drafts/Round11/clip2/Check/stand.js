// What people and the demon touch where the scene puts them. Radius of a body .34, from the knee to the head.
const W=require('./walk.js'),B=require('./boxes.js');const R=W.rooms;
const at=(room,name,p,r,lo=.4,hi=1.7)=>{const o=[];for(const b of R[room].mine){let m=-1;for(let h=lo;h<=hi;h+=.1)m=Math.max(m,W.deep(b,[p[0],p[1]+h,p[2]],r));if(m>0)o.push(b.chain.split('/').slice(2).join('/')+' '+(m*100).toFixed(0)+' cm')}console.log(room,name,p.map(v=>v.toFixed(2)).join(),o.join(' | ')||'free')};
// The leaning: hips and feet of the demon beside the bed, for the two moments
for(const x of[-.92,-.22,.22,.92])for(const far of[.52,.3]){const s=Math.sign(x),l=Math.hypot(1,.65),w=[s/l,0,-.65/l];at('Bedroom','leans over '+x+' far '+far,[x+w[0]*(far+.75),0,3.9+w[2]*(far+.75)],.15,.1,1.0)}
for(const n of W.all.filter(r=>r.kind==='node'&&/Stare from|Beside the bed|\/Start$/.test(r.chain))){const room=n.chain.split('/')[1];at(room,n.chain.split('/').pop(),[n.m.p[0],n.m.p[1]-R[room].y0,n.m.p[2]],.34)}
// Whoever comes out of a hiding place, and where the hunter stands before it
for(const h of W.all.filter(r=>r.kind==='HidePlace')){const room=h.chain.split('/')[1],f=B.put(h.m,[0,0,.85]);f[1]-=R[room].y0;at(room,h.chain.split('/').slice(2).join('/')+' front',f,.3)}
