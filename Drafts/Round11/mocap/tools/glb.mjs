import fs from 'fs'; import { qm, rot, add } from './lib.mjs';
// Positions of all nodes at a time of one animation of a glb.
export function glb(file) {
  const b = fs.readFileSync(file), n = b.readUInt32LE(12), j = JSON.parse(b.toString('utf8', 20, 20 + n)), bin = b.subarray(28 + n);
  const size = { SCALAR: 1, VEC3: 3, VEC4: 4 };
  const data = i => { const a = j.accessors[i], v = j.bufferViews[a.bufferView], o = (v.byteOffset || 0) + (a.byteOffset || 0), out = []; for (let k = 0; k < a.count * size[a.type]; k++) out.push(bin.readFloatLE(o + 4 * k)); return out; };
  const parent = []; j.nodes.forEach((x, i) => (x.children || []).forEach(c => parent[c] = i));
  return { names: j.animations.map(a => a.name), pose(name, share) {
    const a = j.animations.find(x => x.name === name), over = {};
    let end = 0; for (const s of a.samplers) { s.t ??= data(s.input); s.v ??= data(s.output); end = Math.max(end, s.t.at(-1)); }
    const at = share * end;
    for (const c of a.channels) { const s = a.samplers[c.sampler], w = c.target.path === 'rotation' ? 4 : 3; let k = 0; while (k < s.t.length - 2 && s.t[k + 1] < at) k++; const u = s.t.length < 2 ? 0 : Math.min(1, Math.max(0, (at - s.t[k]) / (s.t[k + 1] - s.t[k]))), p = s.v.slice(k * w, k * w + w), q = s.t.length < 2 ? p : s.v.slice((k + 1) * w, (k + 1) * w + w); const sign = w === 4 && p.reduce((m, x, i) => m + x * q[i], 0) < 0 ? -1 : 1; let r = p.map((x, i) => x * (1 - u) + q[i] * u * sign); if (w === 4) { const m = Math.hypot(...r); r = r.map(x => x / m); } (over[c.target.node] ??= {})[c.target.path] = r; }
    const P = {}, W = [];
    const world = i => { if (W[i]) return W[i]; const x = { translation: [0, 0, 0], rotation: [0, 0, 0, 1], scale: [1, 1, 1], ...j.nodes[i], ...over[i] }; if (parent[i] === undefined) return W[i] = x; const u = world(parent[i]); return W[i] = { translation: add(u.translation, rot(u.rotation, x.translation.map((v, k) => v * u.scale[k]))), rotation: qm(u.rotation, x.rotation), scale: u.scale.map((v, k) => v * x.scale[k]) }; };
    j.nodes.forEach((x, i) => P[x.name] = world(i).translation); return { P, end };
  } };
}
