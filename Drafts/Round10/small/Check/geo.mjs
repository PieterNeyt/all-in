// The rooms of the castle as triangles and boxes in their own measures, straight from the scene. Kept in a file, because reading takes long.
import * as W from '../../../../AgentScripts/trailer/world.mjs';
import fs from 'fs';
import os from 'os';
import path from 'path';
export const names = ['Hall', 'Bedroom', 'Arched corridor', 'Library', 'Shrinking corridor', 'BathHouse', 'Clock room', 'Portrait gallery', 'Entrance corridor', 'Dining hall'];
const kept = path.join(os.tmpdir(), 'smallrooms');
const eye = [1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0];

function read() {
    fs.mkdirSync(kept, { recursive: true });
    const roots = W.load('Assets/Scenes/Castle.unity');
    const text = fs.readFileSync(path.join(W.project, 'Assets/Scenes/Castle.unity'), 'latin1');
    const object = new Map(), parent = new Map(), pose = new Map(), called = new Map(), boxes = [];
    // Boxes are no part of what world.mjs reads.
    const re = /^--- !u!(\d+) &(-?\d+)( stripped)?/gm;
    let last = re.exec(text);
    while (last) {
        const next = re.exec(text), type = last[1], id = last[2];
        if (!last[3] && ['1', '4', '65'].includes(type)) {
            const part = text.slice(last.index, next ? next.index : text.length), owner = /m_GameObject: \{fileID: (-?\d+)/.exec(part)?.[1];
            const v = (k, n) => { const o = Object.fromEntries(new RegExp(k + ': \\{([^}]*)\\}').exec(part)[1].split(',').map(p => p.trim().split(': '))); return n.split('').map(c => +o[c]); };
            if (type === '1') called.set(id, /m_Name: (.*)/.exec(part)[1].trim());
            else if (type === '4') { object.set(owner, id); parent.set(id, /m_Father: \{fileID: (-?\d+)/.exec(part)[1]); pose.set(id, { m: W.matrix(v('m_LocalPosition', 'xyz'), v('m_LocalRotation', 'xyzw'), v('m_LocalScale', 'xyz')), owner }); }
            else if (!/m_IsTrigger: 1/.test(part)) boxes.push({ owner, size: v('m_Size', 'xyz'), center: v('m_Center', 'xyz') });
        }
        last = next;
    }
    const all = {};
    for (const name of names) {
        const root = roots.find(r => r.name === name), xs = [], of = [], ofs = [];
        const go = (n, m, trail) => {
            if (!n.active) return;
            const mesh = n.mesh && n.shown && W.meshOf(n.mesh);
            if (mesh) {
                ofs.push(trail);
                const count = mesh.place.length / 3, v = [];
                for (let i = 0; i < count; i++) v.push(...W.point(m, [mesh.place[i * 3], mesh.place[i * 3 + 1], mesh.place[i * 3 + 2]]));
                // Only the finest shape of it: the others come after it in the same list.
                const first = mesh.fine ?? mesh.tri.length;
                for (let t = 0; t + 2 < first; t += 3) { for (let i = 0; i < 3; i++) { const k = mesh.tri[t + i] * 3; xs.push(v[k], v[k + 1], v[k + 2]); } of.push(ofs.length - 1); }
            }
            for (const k of n.kids) go(k, W.times(m, W.matrix(k.t, k.r, k.s)), trail + '/' + k.name);
        };
        go(root, eye, '');
        const ports = {}, vents = [], wanted = name === 'Hall' ? ['Left', 'Right', 'UpperLeft', 'UpperRight'] : ['Previous', 'Next', 'Hall'];
        const at = (n, m) => { for (const k of n.kids) { const o = W.times(m, W.matrix(k.t, k.r, k.s)); if (wanted.includes(k.name) && (name === 'Hall' ? n === root : n.name === 'Ports')) ports[k.name] = o; if (k.name === 'Vent' && !k.mesh) vents.push(o); at(k, o); } };
        at(root, eye);
        all[name] = { ofs, ports, vents, boxes: [] };
        fs.writeFileSync(path.join(kept, name + '.xyz'), Buffer.from(new Float32Array(xs).buffer));
        fs.writeFileSync(path.join(kept, name + '.of'), Buffer.from(new Uint16Array(of).buffer));
    }
    for (const b of boxes) {
        let id = object.get(b.owner), m = eye, trail = [];
        while (id && pose.has(id)) {
            const p = pose.get(id), name = called.get(p.owner) ?? '';
            if (parent.get(id) === '0') { if (all[name]) all[name].boxes.push({ m, size: b.size, center: b.center, name: trail.join('/') }); break; }
            m = W.times(p.m, m); trail.unshift(name); id = parent.get(id);
        }
    }
    fs.writeFileSync(path.join(kept, 'all.json'), JSON.stringify(all));
}
if (!fs.existsSync(path.join(kept, 'all.json'))) read();
const all = JSON.parse(fs.readFileSync(path.join(kept, 'all.json'), 'utf8'));
const buffer = f => { const b = fs.readFileSync(path.join(kept, f)); return b.buffer.slice(b.byteOffset, b.byteOffset + b.length); };
export function room(name) {
    const r = all[name];
    r.xyz ??= new Float32Array(buffer(name + '.xyz'));
    r.of ??= new Uint16Array(buffer(name + '.of'));
    return r;
}
export { W };
