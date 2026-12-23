// Draws the middle and the ends of every shot outside Unity, to judge the staging: rooms, doors and people are the real ones, light and poses are not.
// node stage.mjs <folder> [name of a shot ...]
import * as W from './world.mjs';
import { shots } from './plan.mjs';
import fs from 'fs';

const [folder, ...only] = process.argv.slice(2), scenes = {}, models = {};
const Model = { Nerd: '1 The IT nerd', Driver: '2 The big one', Tourist: '3 The tiny tourist', Bro: '4 The gym bro', Host: 'The Host' }, Eye = { Nerd: 1.76, Driver: 1.4 }, Radius = { Nerd: 0.22, Driver: 0.34, Tourist: 0.27, Bro: 0.27, Host: 0.25 };
const arr = p => [p.x, p.y, p.z], problems = [];

function scene(set) {
    if (scenes[set]) return scenes[set];
    const roots = W.load(`Assets/Scenes/${set}.unity`), rooms = {};
    for (const r of roots) { rooms[r.name] = r; if (set === 'Castle') { r.t = [0, 0, 0]; r.r = [0, 0, 0, 1]; } }
    return scenes[set] = rooms;
}
const frameOf = (room, name) => { const n = W.all(room).find(k => k.name === 'Door ' + name) ?? W.all(room).find(k => k.name === name); if (!n) throw new Error(`${room.name} has no door ${name}`); return W.matrixOf(n); };

export function placeAt(marks, t) {
    let i = marks.findIndex(m => m.t > t);
    if (i === 0 || marks.length === 1) i = 1;
    if (i < 0) i = marks.length - 1;
    const a = marks[Math.max(0, i - 1)], b = marks[Math.min(i, marks.length - 1)], k = b.t > a.t ? Math.min(1, Math.max(0, (t - a.t) / (b.t - a.t))) : 0;
    const turn = b.turn !== 999 ? b.turn : a !== b ? Math.atan2(b.x - a.x, b.z - a.z) * 180 / Math.PI : 0;
    return { at: [a.x + (b.x - a.x) * k, a.y + (b.y - a.y) * k, a.z + (b.z - a.z) * k], turn };
}

export function draw(s, share, w = 640, h = 360) {
    const rooms = scene(s.set), here = rooms[s.room], t = share * (s.end - s.start), base = s.set === 'Castle' ? [1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0] : W.matrixOf(here);
    const shown = [here], back = [];
    for (const j of s.joins) {
        // The two leaves stand 0.6 m from the wall each, in the hall 0.38.
        const room = rooms[j.room], own = frameOf(room, j.port), to = frameOf(here, j.to), gap = here.name === 'Hall' ? 0.985 : 1.21;
        const flip = [-1, 0, 0, 0, 1, 0, 0, 0, -1, 0, 0, gap], m = W.times(W.times(to, flip), W.inverse(own));
        back.push([room, m]);
    }
    const turned = [];
    for (const d of s.doors) {
        const room = rooms[d.room], frame = W.all(room).find(k => k.name === 'Door ' + d.name) ?? W.find(room, d.name);
        const open = Math.min(1, Math.max(0, (t - d.opens) / d.takes)) * (1 - Math.min(1, Math.max(0, (t - d.shuts) / d.takes))) * d.wide;
        for (const leaf of W.all(frame).filter(n => /^Leaf/.test(n.name))) { turned.push([leaf, leaf.r]); leaf.r = W.yaw(-Math.sign(leaf.t[0]) * open); }
    }
    const p = new W.Picture(w, h), c = s.camera, e = c.isEven ? share : share * share * (3 - 2 * share);
    let from = W.point(base, W.mix(arr(c.from), arr(c.fromEnd), e)), to = W.point(base, W.mix(arr(c.to), arr(c.toEnd), e));
    if (c.eyes) { const k = placeAt(s.cast.find(a => a.who === c.eyes).marks, t); from = W.point(base, W.add(k.at, [0, Eye[c.eyes], 0])); }
    p.look(from, to, c.fov + (c.fovEnd - c.fov) * e, c.roll);
    for (const r of shown) p.draw(r, null);
    for (const [r, m] of back) p.draw({ ...r, t: [0, 0, 0], r: [0, 0, 0, 1], s: [1, 1, 1] }, m);
    // How close the nearest wall or thing is to the lens, in the middle of the picture.
    const depth = [...p.z].sort((a, b) => a - b), near = depth[Math.floor(depth.length * 0.05)];
    if (near < 0.35) problems.push(`${s.name} at ${t.toFixed(2)}: something ${near.toFixed(2)} m in front of the lens`);
    const behind = depth.filter(z => z === Infinity).length / depth.length;
    if (behind > 0.02) problems.push(`${s.name} at ${t.toFixed(2)}: ${(behind * 100).toFixed(0)}% of the picture is nothing`);
    for (const a of s.cast) {
        if (a.who === c.eyes) continue;
        models[a.who] ??= W.load(`Assets/Models/${Model[a.who]}.prefab`)[0];
        let k = placeAt(a.marks, t), m;
        if (a.seat) { m = W.matrixOf(W.find(here, a.seat)); m = W.times(m, W.matrix([0, a.who === 'Host' ? -0.15 : -0.1, 0.1], [0, 0, 0, 1], [1, 1, 1])); }
        else m = W.times(base, W.matrix(k.at, W.yaw(k.turn), [1, 1, 1]));
        const isUnder = !/HostStand/.test(a.act) || t >= a.actFrom;
        if (!isUnder) continue;
        p.draw(models[a.who], m);
        const head = p.at(W.point(m, [0, a.seat ? 1.4 : (Eye[a.who] ?? 1.3), 0]));
        const isSeen = head[2] > 0 && head[0] > 0 && head[0] < w && head[1] > 0 && head[1] < h;
        if (!isSeen && share === 0.5) problems.push(`${s.name}: ${a.who} is not in the picture halfway`);
        else if (isSeen) { const i = Math.floor(head[1]) * w + Math.floor(head[0]); if (p.z[i] < head[2] - 0.6 && share === 0.5) problems.push(`${s.name}: ${a.who} stands behind something`); }
    }
    for (const [leaf, r] of turned) leaf.r = r;
    return p;
}

if (process.argv[1].endsWith('stage.mjs')) {
    fs.mkdirSync(folder, { recursive: true });
    const all = shots.filter(s => s.set !== 'Card' && s.set !== 'Arrival' && (!only.length || only.some(n => s.name.startsWith(n))));
    const pictures = all.flatMap(s => [draw(s, 0.08), draw(s, s.name.startsWith("42") ? 0.6 : 0.92)]);
    all.forEach(s => draw(s, 0.5, 320, 180));
    for (let i = 0; i < pictures.length; i += 12) { W.sheet(pictures.slice(i, i + 12), 2, `${folder}/stage ${i / 12 + 1}.png`); console.log(`stage ${i / 12 + 1}: ${all.slice(i / 2, i / 2 + 6).map(s => s.name).join(', ')}`); }
    console.log(problems.join('\n') || 'nothing wrong found');
}
