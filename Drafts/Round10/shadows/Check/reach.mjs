// How many lamps reach a place in the room: over points on the floor, the walls, the gallery, 0.5 m apart. args: scene root [name=range ...]
import { load } from './tree.mjs'; import { turn } from './tree.mjs';
const [scene, root, ...set] = process.argv.slice(2), to = Object.fromEntries(set.map(s => s.split('=')));
const s = load(`Scenes/${scene}.unity`), base = s.lamps.find(l => l.path.startsWith(root + '/')), lamps = s.lamps.filter(l => l.path.startsWith(root + '/') && l.on && l.type !== 1);
const y0 = scene === 'Castle' ? Math.round(Math.min(...lamps.map(l => l.p[1])) / 100) * 100 : 0;
const shell = s.looks.filter(l => l.path.startsWith(root + '/') && (/Shell|Walls|Floor|Gallery|Stairs|Ceiling/.test(l.path)));
let lo = [1e9,1e9,1e9], hi = [-1e9,-1e9,-1e9]; for (const l of lamps) for (let i = 0; i < 3; i++) { lo[i] = Math.min(lo[i], l.p[i] - (i === 1 ? 2 : 1)); hi[i] = Math.max(hi[i], l.p[i] + 1); }
const pts = []; for (let x = lo[0]; x <= hi[0]; x += .5) for (let z = lo[2]; z <= hi[2]; z += .5) { pts.push([x, lo[1], z]); } for (let y = lo[1]; y <= hi[1]; y += .5) { for (let x = lo[0]; x <= hi[0]; x += .5) pts.push([x, y, lo[2]], [x, y, hi[2]]); for (let z = lo[2]; z <= hi[2]; z += .5) pts.push([lo[0], y, z], [hi[0], y, z]); }
const count = r => { let sum = 0, most = 0; const own = new Map(); for (const p of pts) { let n = 0; for (const l of lamps) { const d = p.map((k, i) => k - l.p[i]), far = Math.hypot(...d); if (far > r(l)) continue; if (l.type === 0) { const f = turn(l.q, [0,0,1]); if (d[0]*f[0]+d[1]*f[1]+d[2]*f[2] < far * Math.cos(l.angle * Math.PI / 360)) continue; } n++; own.set(l, (own.get(l) ?? 0) + 1); } sum += n; most = Math.max(most, n); } return { mean: sum / pts.length, most, own }; };
const now = count(l => l.range), then = count(l => +(to[l.name] ?? l.range));
console.log(root, 'lamps', lamps.length, 'mean', now.mean.toFixed(2), 'most', now.most, '-> mean', then.mean.toFixed(2), 'most', then.most);
const by = new Map(); for (const l of lamps) { const b = by.get(l.name + ' ' + l.range + 'm p' + l.power) ?? [0, 0, 0]; b[0]++; b[1] += (now.own.get(l) ?? 0) / pts.length; b[2] += (then.own.get(l) ?? 0) / pts.length; by.set(l.name + ' ' + l.range + 'm p' + l.power, b); }
for (const [k, b] of [...by].sort((a, c) => c[1][1] - a[1][1])) console.log('  ', k.padEnd(34), 'x' + b[0], b[1].toFixed(2), b[2].toFixed(2));
