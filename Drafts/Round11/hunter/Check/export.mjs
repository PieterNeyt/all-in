// The solid boxes, doors, lamps and hiding places of the rooms of the night: node export.mjs <file> <Castle.unity>
// Castle.unity was being rebuilt on 24-12: "git show HEAD:Assets/Scenes/Castle.unity" gives the last whole one. The result is kept in night.txt.
import * as W from '../../../Round10/watch/Check/world.mjs';
import fs from 'fs'; import path from 'path';
const f = v => +v.toFixed(4), lines = [];
const vec = (t, k) => { const m = new RegExp(`${k}: \\{x: ([^,]+), y: ([^,]+), z: ([^}]+)\\}`).exec(t); return [+m[1], +m[2], +m[3]]; };
const box = (room, name, x, y, z, at) => lines.push(['box', room, name, ...x.map(f), ...y.map(f), ...z.map(f), ...at.map(f)].join('|'));

for (const [scene, names] of [['Castle', ['Hall', 'Bedroom', 'Arched corridor', 'Library', 'BathHouse', 'Portrait gallery']], ['Dinner', ['Dining hall']]]) {
    const file = scene === "Castle" ? path.relative(W.project, process.argv[3]) : `Assets/Scenes/${scene}.unity`, roots = W.load(file), nodes = W.objectsOf(file);
    for (const p of W.partsOf(path.join(W.project, file)).values()) {
        const t = p.text, own = p.type === 65 || p.type === 108 ? nodes.get(/m_GameObject: \{fileID: (-?\d+)/.exec(t)[1]) : null;
        if (!own || !/m_Enabled: 1/.test(t)) continue;
        if (p.type === 65 && /m_IsTrigger: 0/.test(t)) (own.boxes ??= []).push([vec(t, 'm_Center'), W.mul(vec(t, 'm_Size'), 0.5)]);
        if (p.type === 108) own.range = +/m_Range: (\S+)/.exec(t)[1];
    }
    const isOn = n => !n || n.active && n.name !== 'Game' && isOn(n.up);
    for (const name of names) {
        const root = roots.find(r => r.name === name) ?? roots.flatMap(r => W.all(r)).find(r => r.name === name && r.kids.length > 3);
        [root.t, root.r, root.up] = [[0, 0, 0], [0, 0, 0, 1], null];
        for (const n of W.all(root)) {
            if (!isOn(n)) continue;
            const m = W.matrixOf(n);
            for (const [middle, half] of n.boxes ?? []) if (!/Leaf|leaf|Touch/.test(n.name)) box(name, n.name.replace('|', ' '), W.way(m, [half[0], 0, 0]), W.way(m, [0, half[1], 0]), W.way(m, [0, 0, half[2]]), W.point(m, middle));
            if (n.range) lines.push(['lamp', name, ...[m[9], m[10], m[11]].map(f), f(n.range)].join('|'));
            if (n.up?.name === 'Ports' || /^Door /.test(n.name) && n.up === root) if (/^(Previous|Next|Hall|Door (Upper)?(Left|Right))$/.test(n.name)) lines.push(['port', name, n.name, ...[m[9], m[10], m[11]].map(f), ...W.way(m, [0, 0, 1]).map(f)].join('|'));
        }
    }
}

// The chair room stands in no scene now: its walls and ways as in Assets/Editor/Models/ChairRoom.cs, a box for every chair.
{
    const r = 'Chair room', w = 6.5, d = 7.5, t = 0.5, high = 8.5, hall = -1.5, side = -4.6, hole = 1.5, floor = z => 0.8 * Math.min(1, Math.max(0, (z + 2.6) / 9.6));
    const add = (n, at, size, yaw = 0, tilt = 0) => { const q = W.matrix([0, 0, 0], W.yaw(yaw), [1, 1, 1]), s = Math.sin(tilt), c = Math.cos(tilt); box(r, n, W.way(q, [size[0] / 2, 0, 0]), W.way(q, [0, c * size[1] / 2, s * size[1] / 2]), W.way(q, [0, -s * size[2] / 2, c * size[2] / 2]), at); };
    add('Floor', [0, -t / 2, (-d - t - 2.6) / 2], [2 * (w + t), t, -2.6 + d + t]);
    const steep = Math.atan2(0.8, 9.6);
    add('Ramp', [0, 0.4 - Math.cos(steep) * t / 2, 2.2 + Math.sin(steep) * t / 2], [2 * (w + t), t, Math.hypot(9.6, 0.8)], 0, -steep);
    add('Floor', [0, 0.8 - t / 2, (7 + d + t) / 2], [2 * w, t, d + t - 7]);
    const open = (alongX, at, door, half) => {
        const put = (from, to, y, tall) => add('Wall', alongX ? [(from + to) / 2, y, at] : [at, y, (from + to) / 2], alongX ? [to - from, tall, t] : [t, tall, to - from]);
        put(-half - t, door - hole, high / 2, high); put(door + hole, half + t, high / 2, high); put(door - hole, door + hole, (3.8 + high) / 2, high - 3.8);
    };
    open(true, -d - t / 2, hall, w); open(false, -w - t / 2, side, d); open(false, w + t / 2, side, d);
    add('Wall', [0, high / 2, d + t / 2], [2 * w, high, t]);
    for (const s of [-1, 1]) { const a = [3.4 - w, d - 4.2], l = Math.hypot(...a), o = [a[1] / l, -a[0] / l]; add('Slanted wall', [s * ((w + 3.4) / 2 + o[0] * t / 2), high / 2, (d + 4.2) / 2 + o[1] * t / 2], [t, high, l], s * Math.atan2(a[0], a[1]) * 180 / Math.PI); }
    const ways = [[[-1.5, -7.9], [-1.5, -6.7], [-0.2, -5.7], [1.3, -4.3], [1.4, -2.6], [-0.2, -1.4], [-1.6, -0.1], [-1.5, 1.7], [-0.2, 3], [1.5, 4], [1.4, 5.6], [0.1, 6.6]], [[-6.9, side], [-5.7, side], [-4.6, -3.9], [-3.2, -4.3], [-1.9, -5.4], [-0.5, -5.8]], [[6.9, side], [5.7, side], [4.7, -5.3], [3.2, -5], [1.4, -4.1]]];
    const off = (x, z) => Math.min(...ways.flatMap(p => p.slice(1).map((b, i) => { const a = p[i], e = [b[0] - a[0], b[1] - a[1]], k = Math.min(1, Math.max(0, ((x - a[0]) * e[0] + (z - a[1]) * e[1]) / (e[0] ** 2 + e[1] ** 2))); return Math.hypot(x - a[0] - k * e[0], z - a[1] - k * e[1]); })));
    const stacks = [[-4.7, 3.7], [3.7, 5.4], [5.5, 1.7], [-2.2, 6.1], [2.4, -1.5]];
    for (const [x, z] of stacks) add('Stack', [x, floor(z) + 1.5, z], [0.5, 3, 0.5]);
    for (let z = -6.8, row = 0; z < 6.9; z += 0.65, row++) for (let x = -6.05 + row % 2 * 0.36; x < 6.1; x += 0.72)
        if (off(x, z) >= 0.88 && Math.hypot(0.5 - x, 0.9 - z) > 1.55 && !(z > 4.2 && Math.abs(x) > w - (z - 4.2) * 3.1 / 3.3 - 0.6) && ways.every(p => Math.hypot(p[0][0] - x, p[0][1] - z) > 2.1) && stacks.every(s => Math.hypot(s[0] - x, s[1] - z) > 0.7)) add('Chair', [x, floor(z) + 0.45, z], [0.42, 0.9, 0.42]);
    lines.push('port|Chair room|Hall|-1.5|0|-8|0|0|-1', 'port|Chair room|Previous|-7|0|-4.6|-1|0|0', 'port|Chair room|Next|7|0|-4.6|1|0|0', 'lamp|Chair room|-0.5|3|-2.45|15', 'lamp|Chair room|0|4.6|6.6|9');
}

// The hiding places of the plan.
const titles = { 'Arched corridor': 'Arched corridor', 'Portrait gallery': 'Portrait gallery', 'Chair room': 'Chair room', 'Library': 'Library', 'Bath house': 'BathHouse', 'Dining hall': 'Dining hall' };
let room = null;
for (const line of fs.readFileSync(path.join(W.project, 'Plan/MASTERPLAN.md'), 'utf8').split(/\r?\n/)) {
    const title = /^# ([A-Z][a-z]+ ?[a-z]*) \(/.exec(line);
    if (title) room = titles[title[1].trim()] ?? null;
    const p = /^\| S\d \| (\S+) \| (\S+) \| (.*?) \| (\w+) \|/.exec(line);
    if (room && p) lines.push(['hide', room, p[1], /galerij/.test(p[3]) ? 4.7 : 0, p[2], p[3], p[4], /[Hh]okje/.test(p[3]) ? 3 : 5].join('|'));
}
fs.writeFileSync(process.argv[2], lines.join('\n'));
