import fs from 'fs';
import { pathToFileURL } from 'url';
import path from 'path';
const W = await import(pathToFileURL(path.resolve(import.meta.dirname, '../../../../../AgentScripts/trailer/world.mjs')));
const [made, file] = process.argv.slice(2);
const room = W.load('Assets/Rooms/Bedroom.prefab')[0], names = ['Night drawer', 'Night desk drawer', 'Night box', 'Night ropes 0', 'Night ropes 1', 'Night ropes 2', 'Night ropes 3', 'Night scratches', 'Bedroom bed'];
const things = Object.fromEntries(names.map(n => [n, JSON.parse(fs.readFileSync(`${made}/${n}.json`))]));
for (const n of names) console.log(n, things[n].reduce((s, p) => s + p.tri.length / 3, 0), 'triangles');
const one = [1, 1, 1], half = [0, 1, 0, 0], none = [0, 0, 0, 1];
const at = (n, t, r = none, moved = {}) => ({ n, m: W.matrix(t, r, one), moved });
const key = W.load('Assets/Models/Puzzle key.prefab')[0], vent = W.load('Assets/Models/Vent.prefab')[0];
const people = ['2 The big one', '1 The IT nerd', '3 The tiny tourist', '4 The gym bro'].map(n => W.load(`Assets/Models/${n}.prefab`)[0]), eyes = [1.4, 1.76, 1.25, 1.57];
const bodyX = [-0.92, -0.22, 0.22, 0.92], tilt = -87 * Math.PI / 360;
W.find(room, 'Blanket').active = false;
W.find(room, 'Wardrobe door L').r = W.yaw(-34 - 70);
const lid = W.find(vent, 'Lid'), corner = W.find(room, 'Corner');
lid.r = W.yaw(-115);
const q = 150 * Math.PI / 360, cr = corner.r;
corner.r = [cr[3] * Math.sin(q) + cr[0] * Math.cos(q), cr[1] * Math.cos(q) + cr[2] * Math.sin(q), cr[2] * Math.cos(q) - cr[1] * Math.sin(q), cr[3] * Math.cos(q) - cr[0] * Math.sin(q)];
const keys = [[[-2, 0.535, 3.87], 90], [[3.1, 0.655, 3.72], 90], [[3.87, 0.19, -3.93], 90], [[2.4, 0.014, 0.3], 40], [[-0.5, 0.034, 1.05], 60], [[-1.95, 1.385, -4.4], 90]];
const list = [at('Night drawer', [-2, 0.565, 4.1], none, { Drawer: [0, 0, -0.17] }), at('Night desk drawer', [3.1, 0.68, 3.845], none, { Drawer: [0, 0, -0.24] }), at('Night box', [-0.5, 0, 1.25]), at('Night scratches', [1.735, 0, -4.395], half), at('Bedroom bed', [0, 0, 4.41], half)];
const ropes = bodyX.map((x, i) => at(`Night ropes ${i}`, [x, 0.87, 3.9 - 0.45], half));
function draw(p, isFull) {
    p.draw(room);
    p.draw(vent, W.matrix([-1.95, 1.6, -4.46], none, [0.55, 0.55, 0.55]));
    for (const [t, turn] of keys) p.draw(key, W.matrix(t, W.yaw(turn), one));
    for (const { n, m, moved } of [...list, ...isFull ? ropes : []]) for (const part of things[n]) p.mesh(part, W.times(m, W.matrix(W.add(part.t, moved[part.name] ?? [0, 0, 0]), none, one)));
    if (isFull) people.forEach((b, i) => p.draw(b, W.matrix([bodyX[i], 0.87 + 0.3 - 0.12 - 0.05 * eyes[i], 3.9 - eyes[i]], [0, Math.cos(tilt), -Math.sin(tilt), 0], one)));
    return p;
}
const shot = (a, b, fov = 55, isFull = false) => draw(new W.Picture(640, 420).look(a, b, fov), isFull);
W.sheet([shot([-1.2, 1.6, 2.6], [-2, 0.5, 4.1]), shot([2.5, 1.55, 2.9], [3.1, 0.65, 3.8]), shot([3.6, 1.6, -2.3], [3.9, 0.6, -4]), shot([1.4, 1.6, -0.9], [2.4, 0, 0.4]), shot([-0.6, 1.6, -0.3], [-0.4, 0.2, 1.7]), shot([-1.2, 1.65, -2.8], [-1.95, 1.55, -4.4]),
    shot([0.3, 1.5, -1.9], [0.5, 1.2, -4.4]), shot([0.9, 2.2, 0], [0, 0.8, 3]), shot([1.6, 2.3, 0.5], [0, 0.9, 3.1], 55, true), shot([-0.34, 1.17, 3.9], [-0.34, 0.95, 2], 68, true), shot([2.3, 1.5, 2.2], [0, 0.95, 3], 50, true), shot([0, 1.7, -2.5], [0, 1, 3], 45, true)], 3, file);
