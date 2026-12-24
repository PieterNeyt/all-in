// What the shadow maps draw: triangles per lamp, over all the faces of its map. A part counts for a face when its box reaches into it, as in Unity.
import { load, turn } from './tree.mjs';
const add = (a, b) => a.map((k, i) => k + b[i]), sub = (a, b) => a.map((k, i) => k - b[i]), dot = (a, b) => a[0]*b[0]+a[1]*b[1]+a[2]*b[2], r2 = Math.SQRT1_2;
export const level = (l, n) => { const s = l.info.subs.length ? l.info.subs : [l.info.full]; return s[Math.min(n, s.length - 1)]; };
export const throws = l => l.active && (l.cast === 1 || l.cast === 3 || l.cast === 2);
// Middle and half size of its box along the axes of the world.
export function box(l) {
    if (l.box) return l.box; const c = add(l.p, turn(l.q, l.info.c.map((k, i) => k * l.s[i]))), half = [0, 0, 0];
    for (let i = 0; i < 3; i++) { const v = turn(l.q, [0, 1, 2].map(k => k === i ? l.info.e[i] * Math.abs(l.s[i]) : 0)); for (let k = 0; k < 3; k++) half[k] += Math.abs(v[k]); }
    return l.box = { c, half };
}
const cube = [[1,0,0],[-1,0,0],[0,1,0],[0,-1,0],[0,0,1],[0,0,-1]].map(f => [f, ...[[1,0,0],[0,1,0],[0,0,1]].filter(a => !dot(a, f)).flatMap(a => [a, a.map(k => -k)]).map(a => add(f, a).map(k => k * r2))]);
function spot(lamp) { const t = lamp.angle * Math.PI / 360, f = turn(lamp.q, [0,0,1]), r = turn(lamp.q, [1,0,0]), u = turn(lamp.q, [0,1,0]); return [[f, ...[r, r.map(k => -k), u, u.map(k => -k)].map(a => add(f.map(k => k * Math.sin(t)), a.map(k => k * Math.cos(t))))]]; }
export function reaches(lamp, l) { const { c, half } = box(l), d = sub(c, lamp.p); return Math.hypot(...d.map((k, i) => Math.max(0, Math.abs(k) - half[i]))) < lamp.range; }
export function drawn(lamp, looks, weigh = l => level(l, l.force >= 0 ? l.force : 0)) {
    const near = looks.filter(l => throws(l) && reaches(lamp, l)), faces = (lamp.type === 0 ? spot(lamp) : cube).map(planes => {
        let t = 0, n = 0; for (const l of near) { const { c, half } = box(l), d = sub(c, lamp.p); if (planes.slice(1).every(p => dot(p, d) + Math.abs(p[0]) * half[0] + Math.abs(p[1]) * half[1] + Math.abs(p[2]) * half[2] > 0) && dot(planes[0], d) + half.reduce((s, h, i) => s + h * Math.abs(planes[0][i]), 0) > 0) { t += weigh(l); n++; } } return [t, n]; });
    return { faces: faces.length, triangles: faces.reduce((s, f) => s + f[0], 0), draws: faces.reduce((s, f) => s + f[1], 0) };
}
const k = n => (n / 1000).toFixed(0) + 'k';
export function tell(name, looks, lamps, weigh) { let all = 0, f = 0, d = 0; for (const lamp of lamps) { const r = drawn(lamp, looks, weigh); all += r.triangles; f += r.faces; d += r.draws; console.log(`  ${lamp.name.padEnd(24)} ${lamp.type === 0 ? 'spot' : 'point'} ${lamp.range} m  power ${lamp.power}  faces ${r.faces}  ${k(r.triangles)}  draws ${r.draws}`); } console.log(`${name}: ${f} faces, ${k(all)} triangles, ${d} draws`); }
if (process.argv[1].endsWith('count.mjs')) {
    for (const scene of ['Hall', 'Dinner']) { const s = load(`Scenes/${scene}.unity`); tell(scene, s.looks, s.lamps.filter(l => l.active && l.shadow && l.type !== 1)); console.log('  sun with shadow:', s.lamps.filter(l => l.type === 1).map(l => l.name + ' ' + l.shadow).join(', '), ' lamps on', s.lamps.filter(l => l.active).length); }
    const c = load('Scenes/Castle.unity'); console.log('Castle suns', c.lamps.filter(l => l.type === 1).map(l => l.name + ' ' + l.shadow).join(', '));
    const rooms = new Map(); for (const l of c.lamps.filter(l => l.shadow && l.type !== 1)) { const at = l.path.split('/')[0]; rooms.set(at, [...(rooms.get(at) ?? []), l]); }
    for (const [at, lamps] of rooms) { const looks = c.looks.filter(l => l.path.startsWith(at + '/')); for (const l of looks) l.active = !!l.on; tell('Castle ' + at, looks, lamps); }
}
