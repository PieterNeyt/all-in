// Reads the people of the game and him, with the shapes that belong to a danger, and turns as Unity does.
import * as W from './world.mjs';

export const V = (x, y, z) => [x, y, z];
const { add, sub, mul, cross, dot, unit, length, mix } = W;
const rad = Math.PI / 180, clamp = (x, a = 0, b = 1) => Math.min(b, Math.max(a, x));
export const smooth = t => { t = clamp(t); return t * t * (3 - 2 * t); };
export const qmul = (a, b) => [a[3] * b[0] + a[0] * b[3] + a[1] * b[2] - a[2] * b[1], a[3] * b[1] - a[0] * b[2] + a[1] * b[3] + a[2] * b[0], a[3] * b[2] + a[0] * b[1] - a[1] * b[0] + a[2] * b[3], a[3] * b[3] - a[0] * b[0] - a[1] * b[1] - a[2] * b[2]];
const about = (axis, d) => { const s = Math.sin(d * rad / 2); return [axis[0] * s, axis[1] * s, axis[2] * s, Math.cos(d * rad / 2)]; };
// As Quaternion.Euler.
export const euler = (x, y, z) => qmul(qmul(about([0, 1, 0], y), about([1, 0, 0], x)), about([0, 0, 1], z));
export function fromAxes(x, y, z) {
    const t = x[0] + y[1] + z[2];
    let q;
    if (t > 0) { const s = Math.sqrt(t + 1) * 2; q = [(y[2] - z[1]) / s, (z[0] - x[2]) / s, (x[1] - y[0]) / s, s / 4]; }
    else if (x[0] > y[1] && x[0] > z[2]) { const s = Math.sqrt(1 + x[0] - y[1] - z[2]) * 2; q = [s / 4, (y[0] + x[1]) / s, (z[0] + x[2]) / s, (y[2] - z[1]) / s]; }
    else if (y[1] > z[2]) { const s = Math.sqrt(1 + y[1] - x[0] - z[2]) * 2; q = [(y[0] + x[1]) / s, s / 4, (z[1] + y[2]) / s, (z[0] - x[2]) / s]; }
    else { const s = Math.sqrt(1 + z[2] - x[0] - y[1]) * 2; q = [(z[0] + x[2]) / s, (z[1] + y[2]) / s, s / 4, (x[1] - y[0]) / s]; }
    return q;
}
export const lookAlong = (z, up = [0, 1, 0]) => { z = unit(z); const x = unit(cross(up, z)); return fromAxes(x, cross(z, x), z); };

const named = (root, name) => W.find(root, name);
// Every instance is read again, so that two of the same never move together.
export function person(file) {
    const root = W.load(`Assets/Models/${file}.prefab`)[0];
    for (const n of W.all(root)) if (n.name === 'Fist') n.active = false;
    return { root };
}

// He, with the shapes that belong to a danger. As DemonLook, only without anything between two stages of his skin.
export function demon() {
    const file = 'Assets/Models/The Demon.prefab', { nodes, objects } = W.treeOf(file), parts = W.partsOf(file);
    const text = [...parts.values()].filter(p => p.type === 114).map(p => p.text).find(t => t.includes('  Parts:') && t.includes('  Joints:'));
    const filterOf = id => { const game = /m_GameObject: \{fileID: (-?\d+)/.exec(parts.get(id).text)[1]; return objects.get(game); };
    const list = text.slice(text.indexOf('  Parts:'), text.indexOf('  Joints:')).split('  - Filter:').slice(1).map(t => {
        const refs = s => [...s.matchAll(/fileID: (-?\d+), guid: (\w+)/g)].map(m => ({ id: m[1], file: W.fileOf(m[2]) }));
        const [head, open] = t.split('    Open:');
        return { node: filterOf(/fileID: (-?\d+)/.exec(head)[1]), shut: refs(head), open: refs(open) };
    });
    const joints = text.slice(text.indexOf('  Joints:')).split('  - Joint:').slice(1).map(t => ({ node: nodes.get(/fileID: (-?\d+)/.exec(t)[1]), places: [...t.matchAll(/\{x: ([-\d.e]+), y: ([-\d.e]+), z: ([-\d.e]+)\}/g)].slice(0, 4).map(m => m.slice(1).map(Number)) }));
    let root = joints[0].node; while (root.up) root = root.up;
    const p = { root, neck: named(root, 'Neck'), hat: named(root, 'Hat') }, eyes = ['Eye L ball', 'Eye R ball'].map(n => named(root, n));
    // The stages of his skin only have points; how they hang together is in the first one.
    for (const { node, shut, open } of list) { const { tri } = W.meshOf(node.mesh); for (const m of [...shut, ...open]) W.meshOf(m).tri = tri; }
    for (const e of eyes) e.glows = true;
    p.become = (danger, isOpen) => {
        const stages = [0, 0.5, 0.8, 1], near = stages.reduce((b, s, i) => Math.abs(s - danger) < Math.abs(stages[b] - danger) ? i : b, 0);
        for (const { node, shut, open } of list) node.mesh = (isOpen && open.length ? open : shut)[near];
        const k = danger < 0.5 ? 0 : danger < 0.8 ? 1 : 2, f = clamp((danger - stages[k]) / (stages[k + 1] - stages[k]));
        for (const { node, places } of joints) node.t = mix(places[k], places[k + 1], f);
        p.hat.active = danger < 0.66;
    };
    p.become(0, false);
    return p;
}

export function boundsOf(root) {
    const low = [1e9, 1e9, 1e9], high = [-1e9, -1e9, -1e9];
    for (const n of W.all(root)) { const mesh = n.active && n.mesh && W.meshOf(n.mesh); if (!mesh) continue; const m = W.matrixOf(n); for (let i = 0; i < mesh.place.length; i += 3) { const q = W.point(m, [mesh.place[i], mesh.place[i + 1], mesh.place[i + 2]]); for (let k = 0; k < 3; k++) { low[k] = Math.min(low[k], q[k]); high[k] = Math.max(high[k], q[k]); } } }
    return { low, high, size: sub(high, low), middle: mul(add(low, high), 0.5) };
}
