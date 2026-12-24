// Draws the shots of plan.mjs outside Unity: the rooms, lamps, doors, people and loot are those of the game, the poses come from its own code (Check/poses.sh), shadows are not there.
// node stage.mjs <folder> [name of a shot ...]     five moments of every shot
import * as W from './world.mjs';
import { person, demon, euler, qmul, boundsOf, smooth, lookAlong } from './pose.mjs';
import { Set3, View } from './render.mjs';
import { shots, duration } from './plan.mjs';
import fs from 'fs';
import os from 'os';
import path from 'path';
import { execFileSync } from 'child_process';
import { fileURLToPath } from 'url';

const Model = { Nerd: '1 The IT nerd', Driver: '2 The big one', Tourist: '3 The tiny tourist', Bro: '4 The gym bro' };
const arr = p => [p.x, p.y, p.z], Lamps = 0.8, Half = Math.sqrt(0.5);
const roots = W.load('Assets/Scenes/Night.unity');
export const between = (marks, t) => { let i = marks.findIndex(m => m.t > t); if (i < 0) return [marks.at(-1), marks.at(-1), 0]; if (i === 0) return [marks[0], marks[0], 0]; return [marks[i - 1], marks[i], (t - marks[i - 1].t) / (marks[i].t - marks[i - 1].t)]; };
function placeAt(marks, t) {
    const [a, b, k] = between(marks, t);
    return { at: [a.x + (b.x - a.x) * k, a.y + (b.y - a.y) * k, a.z + (b.z - a.z) * k] };
}
const nearest = (room, name, near) => { const of = W.all(room).filter(n => n.name === name); if (!of.length) throw new Error(`${room.name} has no ${name}`); return of.sort((a, b) => W.length(W.sub(W.matrixOf(a).slice(9), near)) - W.length(W.sub(W.matrixOf(b).slice(9), near)))[0]; };
// Ropes along their points, six sides, as Lean.Cord.
function ropesOf(cords) {
    const place = [], tri = [], Sides = 6, Thick = 0.012;
    for (const { points } of cords) {
        const p = points.map(arr), first = place.length / 3;
        p.forEach((at, i) => {
            const way = W.unit(W.sub(p[Math.min(i + 1, p.length - 1)], p[Math.max(i - 1, 0)])), a = W.unit(W.cross(way, [0, 0, 1])), b = W.cross(way, a);
            for (let k = 0; k < Sides; k++) { const turn = k / Sides * 2 * Math.PI; place.push(...W.add(at, W.add(W.mul(a, Math.cos(turn) * Thick), W.mul(b, Math.sin(turn) * Thick)))); }
            if (i) for (let k = 0; k < Sides; k++) { const q = first + (i - 1) * Sides, n = (k + 1) % Sides; tri.push(q + k, q + n, q + Sides + k, q + n, q + Sides + n, q + Sides + k); }
        });
    }
    const color = new Float32Array(place.length); for (let i = 0; i < color.length; i += 3) color.set([0.254, 0.195, 0.102], i);
    return { name: 'Trailer ropes', active: true, shown: true, t: [0, 0, 0], r: [0, 0, 0, 1], s: [1, 1, 1], kids: [], up: null, mesh: { place: new Float32Array(place), color, tri: new Uint32Array(tri) } };
}
const levelAt = (marks, t, key) => { const [a, b, k] = between(marks, t); return a[key] + (b[key] - a[key]) * k; };

// ---- Where every bone is, by the code that also runs in Unity ----
const Rate = 20;
const copy = (name, danger = 0, hunts = false) => { if (name !== 'The Demon') return Model[name] ? person(Model[name]).root : W.load(`Assets/Models/${name}.prefab`)[0]; const him = demon(); him.become(danger, hunts); return him.root; };
const bonesOf = root => { const all = W.all(root); return all.map(n => { const box = n.mesh && n.shown ? boundsOf({ ...n, up: null, t: [0, 0, 0], r: [0, 0, 0, 1], s: [1, 1, 1], kids: [], active: true }) : null, own = box && Number.isFinite(box.low[0]) ? box : null; return { name: n.name, up: all.indexOf(n.up), t: n.t, r: n.r, s: n.s, isOn: n.active, low: own?.low ?? null, high: own?.high ?? null }; }); };
let poses = null;
function posesOf(s) {
    if (poses) return poses[s.name];
    const models = {}, reached = {};
    for (const s of shots) for (const a of s.cast) {
        if (a.who === 'Demon') models['The Demon ' + a.danger] ??= bonesOf(copy('The Demon', a.danger));
        else models[Model[a.who]] ??= bonesOf(copy(a.who));
        if (a.holds) models[a.holds] ??= bonesOf(copy(a.holds));
        if (a.reaches) reached[s.name] = { ...bonesOf(W.find(roots.find(r => r.name === s.room), a.reaches))[0], up: -1, low: null };
    }
    const here = path.dirname(fileURLToPath(import.meta.url)), folder = path.join(os.tmpdir(), 'trailer-poses');
    fs.mkdirSync(folder, { recursive: true });
    const key = process.pid, [asks, gets] = ['asks', 'gets'].map(n => path.join(folder, `${n} ${key}.json`).replaceAll('\\', '/'));
    fs.writeFileSync(asks, JSON.stringify({ plan: { duration, shots, lines: [], sounds: [] }, models, reached }));
    execFileSync('C:/Program Files/Git/bin/bash.exe', [path.join(here, '../../Check/poses.sh').replaceAll('\\', '/'), asks, gets], { stdio: 'inherit' });
    poses = JSON.parse(fs.readFileSync(gets, 'utf8'));
    fs.rmSync(asks); fs.rmSync(gets);
    return poses[s.name];
}

export class Stage {
    constructor(s) {
        this.s = s;
        this.room = roots.find(r => r.name === s.room);
        for (const r of roots) { r.t = [0, 0, 0]; r.r = [0, 0, 0, 1]; }
        this.rooms = [this.room];
        for (const j of s.joins) {
            const next = roots.find(r => r.name === j.room), own = W.matrixOf(this.port(next, j.port)), to = W.matrixOf(this.port(this.room, j.to));
            const m = W.times(W.times(to, [-1, 0, 0, 0, 1, 0, 0, 0, -1, 0, 0, 0]), W.inverse(own));
            next.t = m.slice(9); next.r = lookAlong(m.slice(6, 9));
            this.rooms.push(next);
        }
        for (const r of this.rooms) for (const n of W.all(r)) if (n.name === 'Room lock' || /^Night ropes/.test(n.name)) n.active = s.shows.includes(n.name);
            else if (s.hides.includes(n.name)) n.active = false;
        for (const n of W.all(this.room)) if (n.name === 'Lock spark') n.active = false; else if (n.name === 'Great door bundle' && s.shows.includes(n.name)) n.active = true;
        for (const door of s.welds) { const hung = W.all(W.find(this.room, 'Door ' + door)).find(n => n.name === 'Room lock'); hung.active = true; for (const k of hung.kids) k.active = k.name === 'Lock weld'; }
        this.moves = s.moves.map(m => { const n = nearest(this.room, m.name, arr(m.near)); return { m, n, t: n.t, r: n.r }; });
        this.doors = s.doors.map(d => { const room = roots.find(r => r.name === d.room), frame = W.all(room).find(k => k.name === 'Door ' + d.name); return { d, leaves: W.all(frame).filter(n => /^Leaf/.test(n.name)).map(n => ({ n, r: n.r })) }; });
        this.props = s.props.map(p => ({ p, n: copy(p.model), up: p.hangsOn ? this.moves.find(m => m.m.name === p.hangsOn)?.n ?? W.find(this.room, p.hangsOn) : null }));
        this.props.forEach(({ p, n }) => { n.r = euler(p.turn.x, p.turn.y, p.turn.z); n.t = arr(p.at); n.s = [p.big, p.big, p.big]; });
        this.basket = s.basket.length ? W.find(this.room, 'Gerald basket') : null;
        const moving = new Set([...this.moves.map(m => m.n), ...this.doors.flatMap(d => d.leaves.map(l => l.n)), ...(this.basket ? [this.basket] : [])]);
        this.moving = [...moving];
        this.still = this.rooms.flatMap(r => { const out = []; Set3.flat(r, null, out, n => !moving.has(n)); return out; });
        if (s.cords.length) Set3.flat(ropesOf(s.cords), null, this.still);
        this.lamps = this.rooms.flatMap(r => W.all(r).filter(n => n.light && this.isOn(n)).map(n => ({ ...n.light, at: W.matrixOf(n).slice(9), power: n.light.power * Lamps })));
        this.poses = posesOf(s);
        // The film of how he breaks has no place here: it needs his scripts.
        this.cast = s.cast.filter(a => !a.reel.speed).map((a, i) => {
            const isDemon = a.who === 'Demon', model = copy(isDemon ? 'The Demon' : a.who, a.danger, a.mood === 'Hunts'), hung = { name: 'Trailer ' + a.who, active: true, t: [0, 0, 0], r: [0, 0, 0, 1], s: [1, 1, 1], kids: [], up: null }, root = isDemon ? model : hung;
            if (!isDemon) { hung.kids.push(model); model.up = hung; }
            const thing = a.holds ? copy(a.holds) : null, nodes = [...W.all(root), ...(thing ? W.all(thing) : [])], names = this.poses.bones[i];
            // The light on him hangs there too.
            const bones = names.map((_, k) => k).filter(k => names[k] !== 'Trailer shine');
            if (bones.length !== nodes.length || bones.some((k, j) => names[k] !== nodes[j].name && j > 0 && nodes[j] !== thing)) throw new Error(`${s.name}: the bones of ${a.who} are not the same.`);
            return { a, root, thing, nodes, bones, head: W.find(root, 'Head') };
        });
        this.level = -1;
    }
    isOn(n) { for (; n; n = n.up) if (!n.active) return false; return true; }
    port(room, name) { const n = W.all(room).find(k => k.name === name && k.kids.some(c => c.name === 'Room lock')) ?? W.all(room).find(k => k.name === 'Port ' + name) ?? W.all(room).filter(k => k.name === name)[0]; if (!n) throw new Error(`${room.name} has no port ${name}`); return n; }
    at(t) {
        const { s } = this, share = Math.min(1, Math.max(0, t / (s.end - s.start))), c = s.camera, e = c.isEven ? share : smooth(share);
        let from = W.mix(arr(c.from), arr(c.fromEnd), e), to = W.mix(arr(c.to), arr(c.toEnd), e);
        for (const { m, n, t: rest, r } of this.moves) {
            const [a, b, k] = between(m.marks, t), f = smooth(k);
            n.t = W.add(rest, W.turnBy(r, W.mix(arr(a.shift), arr(b.shift), f)));
            n.r = qmul(r, euler(...W.mix(arr(a.turned), arr(b.turned), f)));
        }
        for (const { d, leaves } of this.doors) { const shut = Math.min(1, Math.max(0, (t - d.shuts) / d.takes)), open = smooth((t - d.opens) / d.takes) * (1 - shut * shut) * d.wide; for (const { n, r } of leaves) n.r = qmul(r, euler(0, -Math.sign(n.t[0]) * open, 0)); }
        if (this.basket) this.basket.t = W.mix([1, 0.55, 0.7], [0.98, 1.75, 0.62], smooth(levelAt(s.basket, t, 'height')));
        const held = [], frame = this.poses.frames[Math.min(this.poses.frames.length - 1, Math.round(t * Rate))];
        this.cast.forEach(({ a, thing, nodes, bones }, i) => {
            nodes.forEach((n, j) => { const at = bones[j] * 8, f = frame[i]; n.t = f.slice(at, at + 3); n.r = f.slice(at + 3, at + 7); if (j === 0 || n === thing) n.active = f[at + 7] === 1; });
            if (thing && (t >= a.holdsFrom || a.rest.takes)) held.push(thing);
        });
        const sh = c.shake; from = W.add(from, [0.02 * sh * Math.sin(t * 11), 0.02 * sh * Math.sin(t * 13 + 1), 0]);
        return { from, to, fov: c.fov + (c.fovEnd - c.fov) * e, roll: c.roll, held };
    }

    draw(t, w = 640, h = 360) {
        const { s } = this, { from, to, fov, roll, held } = this.at(t), level = levelAt(s.lamps, t, 'level');
        const glows = s.lights.filter(l => t >= l.on && t < l.off).map(l => ({ at: l.hangsOn ? W.add(placeAt(s.cast.find(a => a.who === l.hangsOn).marks, t).at, arr(l.at)) : arr(l.at), power: l.power, range: l.range, color: arr(l.color) }));
        const lamps = [...this.lamps.map(l => ({ ...l, power: l.power * level })), ...glows], ambient = [0.05, 0.055, 0.075].map(x => x * (0.4 + 0.6 * level));
        const key = JSON.stringify([level, glows.map(g => g.at.map(x => +x.toFixed(1)))]);
        if (key !== this.key) { for (const x of this.still) Set3.light(x, lamps, ambient); this.key = key; }
        const p = this.view?.w === w && this.view.h === h ? this.view : new View(w, h);
        this.view = p; p.clear(); p.gain = 2.2; p.look(from, to, fov, roll);
        for (const x of this.still) p.show(x);
        const live = [], put = (n, id) => { const out = []; Set3.flat(n, n.up ? W.matrixOf(n.up) : null, out); out.forEach(x => live.push([x, id])); };
        this.moving.forEach((n, i) => put(n, 100 + i));
        for (const { p: prop, n, up } of this.props) if (t >= prop.on && t < prop.off) { const out = []; Set3.flat(n, up && W.matrixOf(up), out); out.forEach(x => live.push([x, 200])); }
        held.forEach(n => put(n, 201));
        // The light that falls on people only, as Follow of TrailerBody.
        const shines = this.cast.map(({ a, ...who }) => { const head = W.matrixOf(who.head).slice(9), way = W.unit([from[0] - head[0], 0, from[2] - head[2]]); return { at: W.add([head[0], 2.4, head[2]], W.add(W.mul(way, 1.3), W.mul(W.cross([0, 1, 0], way), 0.9))), range: 5, power: a.who === 'Demon' ? 3 + 2 * a.danger : s.faces, color: [1, 0.87, 0.74] }; }), onPeople = [...lamps, ...shines];
        this.cast.forEach(({ root }, i) => put(root, i));
        for (const [x, id] of live) { Set3.light(x, id < 100 || id === 201 ? onPeople : lamps, ambient); p.show(x, id); }
        return p;
    }

    // The same as the sidecar of Unity: where every head and every body is in the picture, from 0 to 1, and how much of the head is seen.
    boxes(p) {
        const out = [];
        const boxOf = root => { const q = []; for (const n of W.all(root)) { const mesh = n.active && n.mesh && this.isOn(n) && W.meshOf(n.mesh); if (!mesh) continue; const m = W.matrixOf(n); for (let k = 0; k < mesh.place.length; k += 9) { const d = p.at(W.point(m, [mesh.place[k], mesh.place[k + 1], mesh.place[k + 2]])); if (d[2] > 0) q.push(d); } } if (!q.length) return null; const xs = q.map(d => d[0] / p.w), ys = q.map(d => d[1] / p.h); return [Math.min(...xs), Math.min(...ys), Math.max(...xs), Math.max(...ys)].map(x => +x.toFixed(3)); };
        if (this.s.watch.some(w => w.who === 'Gerald')) { const him = W.find(this.room, 'Gerald at the window'); out.push({ who: 'Gerald', head: boxOf(W.find(him, 'Head')), body: boxOf(him), seen: 1 }); }
        this.cast.forEach(({ a, ...who }, i) => {
            const head = boxOf(who.head); let seen = 0, all = 1;
            if (head) { all = 0; for (let y = Math.max(0, Math.floor(head[1] * p.h)); y < Math.min(p.h, head[3] * p.h); y++) for (let x = Math.max(0, Math.floor(head[0] * p.w)); x < Math.min(p.w, head[2] * p.w); x++) { all++; if (p.own[y * p.w + x] === i) seen++; } }
            out.push({ who: a.who, head, body: boxOf(who.root), seen: +(seen / (all || 1)).toFixed(2) });
        });
        return out;
    }
}

if (process.argv[1].endsWith('stage.mjs')) {
    const [folder, ...only] = process.argv.slice(2);
    fs.mkdirSync(folder, { recursive: true });
    for (const s of shots.filter(s => s.set !== 'Card' && (!only.length || only.some(n => s.name.startsWith(n))))) {
        const stage = new Stage(s), long = s.end - s.start, pictures = [];
        for (const k of [0, 0.2, 0.4, 0.6, 0.8, 1]) {
            const t = Math.min(long - 1 / 60, long * k), p = stage.draw(t);
            console.log(s.name, t.toFixed(2), stage.boxes(p).map(b => `${b.who} head ${b.head} seen ${b.seen}`).join(' | '));
            pictures.push({ w: p.w, h: p.h, c: p.c.slice() });
        }
        W.sheet(pictures, 3, `${folder}/${s.name}.png`);
    }
}
