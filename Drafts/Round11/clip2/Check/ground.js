// NpcRoomGround of Assets/Scripts/NpcGround.cs, by hand, in places of the room.
const Cell=.25,Head=1.8,Climb=.34,Narrowest=.3,SX=[1,0,-1,0,1,-1,-1,1],SZ=[0,1,0,-1,1,1,-1,-1];
const dot=(a,b)=>a[0]*b[0]+a[1]*b[1]+a[2]*b[2];
module.exports=class{constructor(boxes,ports,outs){Object.assign(this,{ports,outs});
 const R=b=>[0,2].map(k=>Math.abs(b.X[k])*b.half[0]+Math.abs(b.Y[k])*b.half[1]+Math.abs(b.Z[k])*b.half[2]);
 let a=1e9,A=-1e9,c=1e9,C=-1e9;for(const b of boxes){const r=R(b);a=Math.min(a,b.p[0]-r[0]);A=Math.max(A,b.p[0]+r[0]);c=Math.min(c,b.p[2]-r[1]);C=Math.max(C,b.p[2]+r[1])}
 this.left=a;this.back=c;const w=this.w=Math.ceil((A-a)/Cell),d=this.d=Math.ceil((C-c)/Cell),col=[];
 const cl=(v,m)=>Math.max(0,Math.min(m,v));
 for(const b of boxes){const r=R(b);for(let z=cl(Math.floor((b.p[2]-r[1]-c)/Cell),d-1);z<=Math.min(d-1,Math.floor((b.p[2]+r[1]-c)/Cell));z++)for(let x=cl(Math.floor((b.p[0]-r[0]-a)/Cell),w-1);x<=Math.min(w-1,Math.floor((b.p[0]+r[0]-a)/Cell));x++){
  const l=[a+(x+.5)*Cell-b.p[0],-b.p[1],c+(z+.5)*Cell-b.p[2]];let lo=-1e9,hi=1e9;
  [[b.X,b.half[0]],[b.Y,b.half[1]],[b.Z,b.half[2]]].forEach(([ax,h])=>{const s=dot(l,ax);if(Math.abs(ax[1])<1e-4){if(Math.abs(s)>h)hi=lo;return}const p=(-h-s)/ax[1],q=(h-s)/ax[1];lo=Math.max(lo,Math.min(p,q));hi=Math.min(hi,Math.max(p,q))});
  if(lo<hi)(col[z*w+x]??=[]).push([lo,hi])}}
 this.spots=[];this.first=[];this.count=[];for(let i=0;i<w*d;i++){this.first[i]=this.spots.length;const k=col[i];if(k){k.sort((p,q)=>p[0]-q[0]);let top=k[0][1];for(let j=1;j<=k.length;j++){if(j===k.length||k[j][0]-top>=Head)this.spots.push([i%w,Math.floor(i/w),top]);if(j<k.length)top=Math.max(top,k[j][1])}}this.count[i]=this.spots.length-this.first[i]}
 const S=this.spots,n=this.next=S.map(s=>SX.map((_,k)=>this.find(s[0]+SX[k],s[1]+SZ[k],s[2],k<4?Climb:Climb*1.4)));
 n.forEach(q=>{for(let k=4;k<8;k++)if(q[k-4]<0||q[(k-3)%4]<0)q[k]=-1});
 const e=this.clear=S.map((_,i)=>[0,1,2,3].some(k=>n[i][k]<0)?Cell/2:1e9);
 let ring=e.map((v,i)=>i).filter(i=>e[i]<1);while(ring.length){const nx=[];for(const i of ring)for(let k=0;k<8;k++){const m=n[i][k],l=e[i]+(k<4?Cell:Cell*1.414);if(m>=0&&e[m]>l+1e-9){e[m]=l;nx.push(m)}}ring=nx}
 const re=new Uint8Array(S.length),st=ports.map((p,i)=>{const s=this.at(p.map((v,k)=>v-outs[i][k]*.9),Narrowest);if(s<0)throw new Error('port '+i);return s});
 while(st.length){const i=st.pop();if(re[i])continue;re[i]=1;for(const m of n[i])if(m>=0&&!re[m]){if(e[m]>=Narrowest)st.push(m);else re[m]=1}}
 for(let i=0;i<S.length;i++)if(!re[i])e[i]=0}
 find(x,z,h,most){if(x<0||z<0||x>=this.w||z>=this.d)return-1;const c=z*this.w+x;let b=-1;for(let i=this.first[c];i<this.first[c]+this.count[c];i++){const o=Math.abs(this.spots[i][2]-h);if(o<=most){b=i;most=o}}return b}
 cell(p,h,m){return this.find(Math.floor((p[0]-this.left)/Cell),Math.floor((p[2]-this.back)/Cell),h,m)}
 at(p,l){const s=this.cell(p,p[1],.8);return s>=0&&this.clear[s]>=l?s:-1}
 near(p){let b=-1,c=1e9;for(let x=-3;x<=3;x++)for(let z=-3;z<=3;z++){const s=this.at([p[0]+x*Cell,p[1],p[2]+z*Cell],Narrowest);if(s<0)continue;const f=x*x+z*z+Math.abs(this.spots[s][2]-p[1]);if(f<c){c=f;b=s}}return b}
 place(i){const s=this.spots[i];return[this.left+(s[0]+.5)*Cell,s[2],this.back+(s[1]+.5)*Cell]}
 sees(a,b){const f=Math.hypot(b[0]-a[0],b[2]-a[2]),n=Math.max(1,Math.ceil(f/(Cell*.6))),s0=this.near(a);if(s0<0)return false;let h=this.spots[s0][2],had=1e9;const strict=false;for(let i=0;i<=n;i++){const t=i/n,p=a.map((v,k)=>v+(b[k]-v)*t),s=this.cell(p,h,Climb*1.4);if(s<0||this.clear[s]<Narrowest&&(f*t>.5||strict&&this.clear[s]<had&&i>0))return false;had=this.clear[s];h=this.spots[s][2]}return Math.abs(h-b[1])<.8}
 route(a,b){if(this.sees(a,b))return[b];const s=this.near(a),t=this.near(b);if(s<0||t<0)return null;const cost={[s]:0},from={},q=[[0,s]],done=new Set();const g=this.place(t);
  while(q.length){let bi=0;for(let i=1;i<q.length;i++)if(q[i][0]<q[bi][0])bi=i;const[,i]=q.splice(bi,1)[0];if(i===t)break;if(done.has(i))continue;done.add(i);this.next[i].forEach((m,k)=>{if(m<0||this.clear[m]<Narrowest)return;const f=cost[i]+(k<4?Cell:Cell*1.414)*(1+Math.max(0,.75-this.clear[m])*1.5);if(cost[m]<=f)return;cost[m]=f;from[m]=i;const p=this.place(m);q.push([f+Math.hypot(p[0]-g[0],p[1]-g[1],p[2]-g[2]),m])})}
  if(!(t in cost))return null;const c=[b];for(let i=t;i!==s;i=from[i])c.push(this.place(i));c.reverse();const w=[];let h=a;for(let i=0;i<c.length;){let f=i;while(f+1<c.length&&this.sees(h,c[f+1]))f++;h=c[f];w.push(h);i=f+1}return w}
};
