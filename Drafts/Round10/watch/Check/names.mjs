import * as W from './world.mjs';
const roots = W.load('Assets/Scenes/Castle.unity');
for (const r of roots) console.log(r.name, r.active, r.t.map(v=>+v.toFixed(2)).join(' '), r.kids.length, W.all(r).filter(n=>n.mesh).length, r.kids.slice(0,14).map(k=>k.name).join(','));
