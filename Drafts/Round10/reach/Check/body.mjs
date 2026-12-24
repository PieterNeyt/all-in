// The body of Player.Move and the pull of Chain on the real colliders, with PhysX itself (the wasm build), as Unity uses it for a CharacterController.
// PHYSX is the folder of the npm package physx-js-webidl.
import {pathToFileURL} from 'url';import fs from 'fs';
const PxInit=(await import(pathToFileURL(process.env.PHYSX+'/physx-js-webidl.mjs').href)).default;
// It was made for a browser, so for a moment this is one.
const real=globalThis.process,wasmBinary=fs.readFileSync(real.env.PHYSX+'/physx-js-webidl.wasm');globalThis.window=globalThis;globalThis.process=undefined;
export const Px=await PxInit({wasmBinary,printErr(){}});globalThis.process=real;delete globalThis.window;
const v3=(x,y,z)=>new Px.PxVec3(x,y,z);
export const BODIES={thin:{eye:1.76,tall:1.95,low:1.15,high:2.6,r:.22,waist:.15,mass:60,strong:false},big:{eye:1.4,tall:1.6,low:.8,high:2.05,r:.34,waist:.31,mass:95,strong:true}};
const alloc=new Px.PxDefaultAllocator(),err=new Px.PxDefaultErrorCallback(),found=Px.CreateFoundation(Px.PHYSICS_VERSION,alloc,err),tol=new Px.PxTolerancesScale(),physics=Px.CreatePhysics(Px.PHYSICS_VERSION,found,tol);
export class World{
  constructor(boxes){
    const d=new Px.PxSceneDesc(tol);d.gravity=v3(0,-9.81,0);d.cpuDispatcher=Px.DefaultCpuDispatcherCreate(0);d.filterShader=Px.DefaultFilterShader();
    this.scene=physics.createScene(d);this.man=Px.CreateControllerManager(this.scene);this.man.setOverlapRecoveryModule(true);
    this.mat=physics.createMaterial(.6,.6,0);this.boxes=[];
    const fl=new Px.PxShapeFlags(Px.PxShapeFlagEnum.eSCENE_QUERY_SHAPE|Px.PxShapeFlagEnum.eSIMULATION_SHAPE),fd=new Px.PxFilterData(1,1,0,0);
    for(const b of boxes){const s=physics.createShape(new Px.PxBoxGeometry(b.half.x,b.half.y,b.half.z),this.mat,true,fl);s.setSimulationFilterData(fd);s.setQueryFilterData(fd);
      const t=new Px.PxTransform(v3(b.p.x,b.p.y,b.p.z),new Px.PxQuat(b.q.x,b.q.y,b.q.z,b.q.w));const a=physics.createRigidStatic(t);a.attachShape(s);this.scene.addActor(a);this.boxes.push({...b,actor:a})}
    this.scene.simulate(1/60);this.scene.fetchResults(true);
    this.none=new Px.PxFilterData(1,1,0,0);
  }
  // Between two places, as a thick line: is it free?
  free(p,h0,h1,r,q){
    const n=9;for(let i=0;i<=n;i++){const t=i/n,x=p.x+(q.x-p.x)*t,y=p.y+(q.y-p.y)*t,z=p.z+(q.z-p.z)*t;for(const b of this.boxes)if(capsuleHits(b,{x,y:y+h0,z},{x,y:y+h1,z},r))return false}return true}
}
const inv=(q,v)=>{const x=-q.x,y=-q.y,z=-q.z,w=q.w,tx=2*(y*v.z-z*v.y),ty=2*(z*v.x-x*v.z),tz=2*(x*v.y-y*v.x);return{x:v.x+w*tx+y*tz-z*ty,y:v.y+w*ty+z*tx-x*tz,z:v.z+w*tz+x*ty-y*tx}};
const boxDist=(b,p)=>{const l=inv(b.q,{x:p.x-b.p.x,y:p.y-b.p.y,z:p.z-b.p.z});return Math.hypot(Math.max(0,Math.abs(l.x)-b.half.x),Math.max(0,Math.abs(l.y)-b.half.y),Math.max(0,Math.abs(l.z)-b.half.z))};
export function capsuleHits(b,lo,hi,r){if((b.p.x-lo.x)**2+(b.p.z-lo.z)**2>(b.half.x+b.half.y+b.half.z+r)**2)return false;const n=Math.max(1,Math.ceil((hi.y-lo.y)/.15));for(let i=0;i<=n;i++){if(boxDist(b,{x:lo.x,y:lo.y+(hi.y-lo.y)*i/n,z:lo.z})<r)return true}return false}
const toward=(a,b,m)=>{const x=b.x-a.x,z=b.z-a.z,l=Math.hypot(x,z);return l<=m||l===0?{...b}:{x:a.x+x/l*m,z:a.z+z/l*m}};
export class Body{
  constructor(world,kind,p){Object.assign(this,{world,k:BODIES[kind],kind});const k=this.k,d=new Px.PxCapsuleControllerDesc();
    d.radius=k.r;d.height=k.tall-.06-2*k.r;d.climbingMode=Px.PxCapsuleClimbingModeEnum[process.env.CLIMB||'eEASY'];d.contactOffset=.03;d.stepOffset=world.step??.3;d.slopeLimit=Math.cos(Math.PI/4);d.material=world.mat;d.upDirection=v3(0,1,0);d.maxJumpHeight=0;d.invisibleWallHeight=0;
    this.half=k.tall/2;d.position=new Px.PxExtendedVec3(p.x,p.y+this.half,p.z);this.c=world.man.createController(d);this.shape();this.f=new Px.PxControllerFilters(world.none);
    this.speed={x:0,z:0};this.fall=0;this.ground=false;this.wish={x:0,z:0};this.stumbling=-1;this.height=k.tall}
  // Only what stands still counts: two people walk through each other.
  shape(){this.cctFilter=new Px.PxControllerFilterCallbackImpl();this.cctFilter.filter=()=>false}
  get p(){const q=this.c.getPosition();return{x:q.x,y:q.y-this.half,z:q.z}}
  place(p){this.c.setPosition(new Px.PxExtendedVec3(p.x,p.y+this.half,p.z));this.speed={x:0,z:0};this.fall=0}
  move(way,run,dt){
    const k=this.k,pace=run?4.3:2.3;this.wish={x:way.x*pace,z:way.z*pace};this.stumbling-=dt;
    const pull=this.chain?this.chain.pull(this,dt):{x:0,z:0},pulled=pull.x!==0||pull.z!==0,still=way.x===0&&way.z===0;
    const grip=pulled?(still?4.5:9):still?7:9;
    const s=toward(this.speed,this.wish,grip*(this.stumbling>0?.3:1)*dt);this.speed={x:s.x+pull.x,z:s.z+pull.z};
    const was=this.ground&&this.fall>=0;if(was)this.fall=0;else this.fall+=9.81*(this.fall>0?1.5:1.15)*dt;
    const a=this.p;this.f.mCCTFilterCallback=this.cctFilter;
    const fl=this.c.move(v3(this.speed.x*dt,was?-.3:-this.fall*dt,this.speed.z*dt),0,dt,this.f);
    this.ground=fl.isSet(Px.PxControllerCollisionFlagEnum.eCOLLISION_DOWN);const sides=fl.isSet(Px.PxControllerCollisionFlagEnum.eCOLLISION_SIDES),b=this.p;
    this.went={x:(b.x-a.x)/dt,z:(b.z-a.z)/dt};
    if(pulled&&sides){const w=Math.hypot(this.went.x,this.went.z),l=Math.hypot(this.speed.x,this.speed.z);if(l>w){this.speed.x*=w/l;this.speed.z*=w/l}}
  }
}
const Asides=[.35,-.35,.75,-.75,1.1,-1.1,1.5,-1.5,1.9,-1.9],Alongs=[.5,.2,.8],flat=(a,b)=>{const x=b.x-a.x,z=b.z-a.z,l=Math.hypot(x,z)||1;return{x:x/l,z:z/l}};
export class Chain{
  constructor(a,b){this.b=[a,b];a.chain=b.chain=this;this.loose=0;this.max=0}
  pull(who,dt){const Length=1.55,Soft=.2,other=this.b[0]===who?this.b[1]:this.b[0],h=who.p,t=other.p;let wx=t.x-h.x,wz=t.z-h.z;const apart=Math.hypot(wx,wz);this.max=Math.max(this.max,apart);
    if(apart>Length+this.loose+.6)this.loose=apart-Length+Soft;const longer=apart-this.loose-(Length-Soft);if(longer<=0)return{x:0,z:0};
    wx/=apart;wz/=apart;const rate=(other.speed.x-who.speed.x)*wx+(other.speed.z-who.speed.z)*wz,ten=longer<Soft?longer*longer/(2*Soft):longer-Soft/2,force=Math.min(1500,Math.max(0,ten*3000+rate*300*Math.min(1,longer/Soft)));
    if(rate>4.8&&who.stumbling<=-1)who.stumbling=.45;
    let mine={x:wx,z:wz};
    if(Math.abs(t.y-h.y)>1.2){if(this.isNew)this.loose+=1.6*dt}else{const c=this.bend(who,h,t);if(c)mine=flat(h,c);else this.loose=Math.min(this.loose+1.6*dt,Math.max(this.loose,1))}
    const g=force/who.k.mass*Math.min(dt,.04);return{x:mine.x*g,z:mine.z*g}}
  bend(who,h,t){const wide=who.k.r*.9,w=who.world,lo=r=>.35+r,hi=r=>Math.max(.35+r,who.k.tall-r-.1),F=(a,b,r)=>w.free({...a,y:h.y},lo(r),hi(r),r,{...b,y:h.y===undefined?0:b.y??h.y});
    if(F(h,t,wide))return t;const d=flat(this.b[0].p,this.b[1].p),ac={x:d.z,z:-d.x};
    for(const s of Asides){for(const l of Alongs){const m={x:h.x+(t.x-h.x)*l+ac.x*s,y:h.y+(t.y-h.y)*l,z:h.z+(t.z-h.z)*l+ac.z*s};if(F(h,m,wide)&&F(m,t,.08))return m}
      const n={x:h.x+ac.x*s,y:h.y,z:h.z+ac.z*s},f={x:t.x+ac.x*s,y:t.y,z:t.z+ac.z*s};if(F(h,n,wide)&&F(n,f,wide)&&F(f,t,.08))return n}
    return F(h,t,.08)?t:null}
  late(dt){this.loose=Math.max(0,this.loose-.8*dt)}
}
