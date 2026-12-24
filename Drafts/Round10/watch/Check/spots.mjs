// Looks at every place with the real models: does he stand in something, is he seen from where people walk, and a picture of it.
// node spots.mjs <spots.json> <folder> [numbers]
import * as W from './world.mjs'; import fs from 'fs'; import { rooms, trianglesOf } from './rooms.mjs';
const [file, folder, ...only] = process.argv.slice(2), { spots } = JSON.parse(fs.readFileSync(file));
const host = W.load('Assets/Models/The Host.prefab')[0], bones = W.all(host), chair = W.load('Assets/Models/Dining hall chair.prefab')[0], tris = {};
const seg = (p, a, b) => { const d = W.sub(b, a), t = Math.max(0, Math.min(1, W.dot(W.sub(p, a), d) / (W.dot(d, d) || 1))); return W.length(W.sub(p, W.add(a, W.mul(d, t)))); };
function hit(T, a, b, min = 0.02, max = 0.98) {
    const d = W.sub(b, a);
    for (const [p, q, r] of T) {
        const e = W.sub(q, p), f = W.sub(r, p), h = W.cross(d, f), k = W.dot(e, h);
        if (k * Number(process.env.SIDE ?? 1) < 1e-9) continue; // the back of a wall is not drawn
        const s = W.sub(a, p), u = W.dot(s, h) / k; if (u < 0 || u > 1) continue;
        const c = W.cross(s, e), v = W.dot(d, c) / k; if (v < 0 || u + v > 1) continue;
        const t = W.dot(f, c) / k; if (t > min && t < max) return true;
    }
    return false;
}
const pictures = [];
spots.forEach((s, i) => {
    if (only.length && !only.includes(String(i))) return;
    // The water of the bath is seen, but nobody bumps into it. Doors stand where they are shut.
    const T = tris[s.room] ??= trianglesOf(s.room);
    const m = b => W.matrix(b[0], b[1], b[2]);
    // Corners of the room that lie within his body, a little thinner than he is.
    const limbs = [['Hips', 'Neck', 0.13], ['Neck', 'Head', 0.07], ['Upper leg L', 'Lower leg L', 0.05], ['Lower leg L', 'Foot L', 0.04], ['Upper leg R', 'Lower leg R', 0.05], ['Lower leg R', 'Foot R', 0.04], ['Upper arm L', 'Lower arm L', 0.03], ['Upper arm R', 'Lower arm R', 0.03]];
    const at = n => s.bones[bones.findIndex(b => b.name === n)][0], bad = {};
    for (const [a, b, r] of limbs) { const p = at(a), q = at(b); if (hit(T, p, q, 0, 1)) bad[a] = 'through'; }
    const h = at('Head'), top = [h[0], h[1] + 0.32, h[2]]; if (hit(T, h, top, 0, 1)) bad.Head = 'through';
    const from = s.sees.filter(p => !hit(T, [p[0], p[1] + 1.65, p[2]], s.face, 0.02, 0.97)), seen = from.length, off = p => Math.abs(Math.hypot(p[0] - s.at[0], p[2] - s.at[2]) - s.near - 2);
    // The closest place from where the walls really let him be seen.
    if (seen) { const p = from.sort((a, b) => off(a) - off(b))[0]; s.eye = [p[0], p[1] + 1.65, p[2]]; }
    console.log(String(i).padStart(2), s.room.padEnd(19), s.pose.padEnd(10), `really seen from ${seen} of ${s.sees.length}`, JSON.stringify(bad) === '{}' ? '' : 'BODY ' + JSON.stringify(bad));
    const p = new W.Picture(480, 300).look(s.eye, W.mix(s.face, [s.at[0], s.face[1] - 0.5, s.at[2]], 0.5), 55);
    const game = W.all(rooms[s.room]).find(n => n.name === 'Game');
    if (game) game.active = false;
    p.put(rooms[s.room]);
    // Each bone where the pose put it.
    bones.forEach((b, k) => { if (b.mesh && b.shown) p.mesh(W.meshOf(b.mesh), m(s.bones[k]), [1.5, 1.5, 1.5]); });
    if (s.pose === 'SitOwn') p.draw(chair, W.matrix(s.at, W.yaw(s.turn), [1, 1, 1]));
    for (let k = 0; k < p.c.length; k++) p.c[k] = Math.min(255, 255 * Math.pow(p.c[k] / 255, 0.6) * 1.15);
    const l = i + 1; for (let k = 0; k < l; k++) for (let y = 0; y < 5; y++) for (let x = 0; x < 3; x++) { const o = ((4 + y + 7 * Math.floor(k / 40)) * 480 + 4 + (k % 40) * 5 + x) * 3; p.c.set(k % 10 === 9 ? [255, 90, 90] : [255, 230, 60], o); }
    pictures.push(p);
});
for (let k = 0; k < pictures.length; k += 12) W.sheet(pictures.slice(k, k + 12), 3, `${folder}/spots ${k / 12 + 1}.png`);
