// Rough store pictures, outside Unity, with the stage of the trailer: rooms, people, loot and lamps are those of the game.
// node draw.mjs <idea> <wide|tall> <folder>   writes <idea> <kind>.raw.png at twice the size, without the title. title.mjs puts the name on it.
import fs from 'fs';
import { Stage } from '../../../Round11/trailer/AgentScripts/trailer/stage.mjs';
import { pose } from '../../../Round11/trailer/AgentScripts/trailer/pose.mjs';
import * as W from '../../../Round11/trailer/AgentScripts/trailer/world.mjs';

const v = ([x, y, z]) => ({ x, y, z });
const cam = (from, to, fov, roll = 0) => ({ from: v(from), to: v(to), fromEnd: v(from), toEnd: v(to), fov, fovEnd: fov, shake: 0, roll, eyes: '', isEven: false });
const light = (at, power, range, color) => ({ at: v(at), power, range, color: v(color), on: 0, off: 99, hangsOn: '' });
// Stands at `to` at the moment of the picture; whoever comes from elsewhere is walking.
const go = (who, from, to, more = {}) => ({ who, pose: 'Stand', holds: more.holds ?? '', holdsFrom: 0, reaches: '', reachesFrom: 0, danger: more.danger ?? 0, mood: more.mood ?? 'Stares', crouch: more.crouch ?? 0, looks: [{ t: 0, to: more.look ?? 'camera' }],
    marks: [{ t: 0, x: from[0], y: 0, z: from[1], turn: more.turn ?? 0, turns: 0 }, { t: 1, x: to[0], y: 0, z: to[1], turn: more.turn ?? 0, turns: 0 }] });
const shot = (name, room, camera, more) => ({ name, start: 0, end: 2, set: 'Night', room, camera, cast: [], doors: [], moves: [], props: [], joins: [], lights: [], hides: [], shows: [], lamps: [{ t: 0, level: 1 }], basket: [], watch: [], runsOut: '', darkFrom: 99, faces: 4, ...more });
const Warm = [1, 0.7, 0.42], Red = [1, 0.26, 0.14], Cold = [0.5, 0.66, 1];

const ideas = {
    // Two friends run at us with a skeleton. He is right behind them, with a claw above each.
    skeleton: kind => shot('skeleton', 'Arched corridor', kind === 'wide' ? cam([-0.25, 0.95, 4.1], [-1.35, 1.28, -3], 42, -4) : cam([0.1, 0.8, 3.75], [0.12, 1.12, -3], 57, -3), {
        lamps: [{ t: 0, level: 0.6 }], faces: 6,
        cast: [go('Driver', [-0.5, -3], [-0.35, 1.2], { holds: 'Skeleton' }), go('Nerd', [0.75, -3.6], [0.75, 0.9]), go('Demon', [0.2, -4.2], [0.2, 0], { danger: 1, mood: 'Drags' })],
        lights: [light([0.1, 2.2, 3.2], 7, 6, Warm), light([0.3, 2.8, -1.4], 18, 7, Red), light([0.4, 0.5, 0.5], 4, 4, Red)],
        claws: { bend: 14, hands: [[-1.05, 1.95, 0.55], [1.15, 2.2, 0.45]] } }),
    // The strong one hides behind a chair in the room full of chairs. It does not work.
    chair: kind => shot('chair', 'Chair room', kind === 'wide' ? cam([0.5, 1.35, -6.9], [1.3, 1.42, 0], 43) : cam([0.15, 1.3, -7.0], [0.2, 1.05, 0], 53), {
        lamps: [{ t: 0, level: 0.8 }], faces: 5,
        cast: [go('Bro', [0.1, -4.6], [0.1, -4.6], { holds: 'Golden chair', turn: 180 }), go('Demon', [0.3, -3.7], [0.3, -3.7], { danger: 1, mood: 'Hunts', look: 'Bro', turn: 180 })],
        lights: [light([-0.6, 2.4, -6.2], 6, 5, Warm), light([1.0, 2.9, -2.8], 14, 6, Red), light([0, 2.5, 3], 9, 9, Cold)],
        claws: { bend: 26, hands: [[0.95, 1.35, -4.55], [-0.75, 1.35, -4.55]] } }),
    // The host greets you. Behind his back they carry his things out.
    smile: kind => shot('smile', 'Hall', kind === 'wide' ? cam([0.9, 1.75, 7.9], [5, 1.93, 7.62], 41) : cam([0.6, 1.65, 7.8], [5, 1.15, 8.06], 60), {
        lamps: [{ t: 0, level: 0.3 }], faces: 3,
        cast: [go('Demon', [2.55, 8.3], [2.55, 8.3], { danger: 0, turn: 265 }),
            go('Bro', [5.4, 5.0], kind === 'wide' ? [4.9, 7.0] : [5.2, 7.45], { holds: 'Golden chair', look: 'Demon', turn: 290 }), go('Driver', [6.4, 4.0], kind === 'wide' ? [5.9, 6.0] : [6.7, 6.95], { holds: 'Skeleton', look: 'Demon', turn: 290 })],
        lights: [light([1.5, 0.9, 7.7], 3, 3, Warm), light([3.4, 2.6, 9.2], 6, 5, Red), light([4.4, 2.8, 6.4], 7, 5, Warm)],
        claws: { bend: 3, hands: kind === 'wide' ? [null, [2.2, 2.02, 8.95]] : null } }),
};
const [idea, kind, folder] = process.argv.slice(2), [w, h] = kind === 'wide' ? [616, 353] : [600, 900], k = 4;
fs.mkdirSync(folder, { recursive: true });
// As the stage, but he uses his hands.
class Picture extends Stage {
    at(t) {
        const made = super.at(t), { a, p } = this.cast.find(c => c.a.who === 'Demon'), end = a.marks[1], { bend, hands } = this.s.claws;
        const target = a.looks[0].to === 'camera' ? made.from : this.headOf(a.looks[0].to, made.from), walks = Math.hypot(end.x - a.marks[0].x, end.z - a.marks[0].z) > 0;
        pose(p, { at: [end.x, 0, end.z], turn: end.turn, gone: walks ? 0.35 : 0, speed: walks ? 2.4 : 0, look: target, bend, tilt: 12, hands });
        return made;
    }
}
const p = new Picture(ideas[idea](kind)).draw(0.97, w * k, h * k);
// Four times as fine as it is shown, with a dark line where one thing ends before another.
const W2 = w * k, H2 = h * k, out = new Uint8Array(w * 2 * h * 2 * 3), sum = new Float32Array(out.length);
for (let y = 0; y < H2; y++) for (let x = 0; x < W2; x++) {
    const i = y * W2 + x, z = p.z[i]; let far = 0;
    for (const [dx, dy] of [[-3, 0], [3, 0], [0, -3], [0, 3]]) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= W2 || Y >= H2) continue; far = Math.max(far, (z - p.z[Y * W2 + X]) / z); }
    const ink = p.own[i] >= 0 || far > 0.2 ? 1 - Math.min(0.8, Math.max(0, far - 0.05) * 9) : 1, j = ((y >> 1) * w * 2 + (x >> 1)) * 3;
    for (let c = 0; c < 3; c++) sum[j + c] += p.c[i * 3 + c] * ink / 4;
}
for (let i = 0; i < out.length; i++) out[i] = sum[i];
fs.writeFileSync(`${folder}/${idea} ${kind}.raw.png`, W.png(w * 2, h * 2, out));
console.log(idea, kind);
