// Writes every mesh that a scene uses as plain numbers, with how often it is seen: node export.mjs <folder> Hall Castle Dinner
import * as W from '../../../../AgentScripts/trailer/world.mjs';
import fs from 'fs';
import path from 'path';
const [out, ...scenes] = process.argv.slice(2);
fs.mkdirSync(out, { recursive: true });
const blob = fs.openSync(path.join(out, 'meshes.bin'), 'w'), meshes = [], known = new Map(), texts = new Map();
let at = 0;
const stand = [];
const half = h => { const e = h >> 10 & 31, f = h & 1023; return (h & 32768 ? -1 : 1) * (e ? 2 ** (e - 15) * (1 + f / 1024) : 2 ** -14 * f / 1024); }, sizes = [4, 2, 1, 1, 2, 2, 1, 1, 2, 2, 4, 4];
function part(file, id) {
    if (!texts.has(file)) { const all = new Map(); for (const p of fs.readFileSync(file, 'latin1').split(/^--- !u!43 &/m).slice(1)) all.set(/^-?\d+/.exec(p)[0], p); texts.set(file, all); }
    return texts.get(file).get(id);
}
function mesh(m) {
    const key = m.file + m.id;
    if (known.has(key)) return known.get(key);
    const p = m.file && part(m.file, m.id);
    if (!p) { known.set(key, null); return null; }
    const count = +/m_VertexCount: (\d+)/.exec(p)[1], wide = /m_IndexFormat: 1/.test(p), index = Buffer.from(/m_IndexBuffer: (\w*)/.exec(p)[1], 'hex');
    const channels = [...p.slice(p.indexOf('m_Channels:')).matchAll(/- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)/g)].map(c => c.slice(1).map(Number));
    const data = Buffer.from(/_typelessdata: (\w*)/.exec(p)[1], 'hex'), strides = [], starts = [];
    for (const [s, o, f, d] of channels) if (d & 15) strides[s] = Math.max(strides[s] ?? 0, o + sizes[f] * (d & 15));
    let q = 0;
    for (let s = 0; s < strides.length; s++) { strides[s] = (strides[s] ?? 0) + 3 & ~3; starts[s] = q; q = q + strides[s] * count + 15 & ~15; }
    const read = (c, i, k) => { const [s, o, f, d] = channels[c]; if (k >= (d & 15)) return 0; const w = starts[s] + strides[s] * i + o; return f === 0 ? data.readFloatLE(w + k * 4) : f === 1 ? half(data.readUInt16LE(w + k * 2)) : f === 2 ? data[w + k] / 255 : data.readInt8(w + k) / 127; };
    const v = new Float32Array(count * 18);
    for (let i = 0; i < count; i++) { let w = i * 18; for (const [c, n] of [[0, 3], [1, 3], [3, 4], [4, 4], [6, 4]]) for (let k = 0; k < n; k++) v[w++] = read(c, i, k); }
    const raw = index.buffer.slice(index.byteOffset, index.byteOffset + index.length), all = wide ? new Uint32Array(raw) : Uint32Array.from(new Uint16Array(raw));
    let lods = [...p.matchAll(/m_IndexStart: (\d+)\s+m_IndexCount: (\d+)/g)].map(x => [+x[1], +x[2]]);
    if (!lods.length || !lods[0][1]) lods = [[0, all.length]];
    fs.writeSync(blob, Buffer.from(v.buffer)); fs.writeSync(blob, Buffer.from(all.buffer));
    const slope = +(/m_LodSlope: (\S+)/.exec(p)?.[1] ?? 0), bias = +(/m_LodBias: (\S+)/.exec(p)?.[1] ?? 0);
    const made = { slope, bias, lods: lods.map(l => l[1] / 3).join(','), at, count, index: all.length, first: lods[0][1], last: lods.at(-1)[1], file: m.file ? path.basename(m.file).replace(/( meshes)?\.\w+$/, '') : '', uses: {} , id: meshes.length };
    made.part = /m_Name: (.*)/.exec(p)[1].trim();
    meshes.push(made);
    at += v.byteLength + all.byteLength;
    known.set(key, made);
    return made;
}
for (const scene of scenes) {
    const count = [0, 0, 0];
    const go = (n, up, room) => {
        const m4 = W.times(up, W.matrix(n.t, n.r, n.s));
        const m = n.mesh && mesh(n.mesh);
        if (m && n.shown) { m.uses[scene] = (m.uses[scene] ?? 0) + 1; count[0]++; count[1] += m.first / 3; count[2] += m.last / 3; stand.push([scene, m.id, ...m4.map(x => +x.toFixed(5)), room, n.active ? 1 : 0].join('\t')); }
        n.kids.forEach(k => go(k, m4, room));
    };
    W.load(`Assets/Scenes/${scene}.unity`).forEach(r => go(r, [1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0], r.name));
    console.log(scene, count.map(Math.round).join(' '));
}
fs.writeFileSync(path.join(out, 'meshes.txt'), meshes.map(m => [m.at, m.count, m.index, m.first, m.last, m.file, m.part, m.slope, m.bias, m.lods, ...scenes.map(s => m.uses[s] ?? 0)].join('\t')).join('\n'));
fs.writeFileSync(path.join(out, 'stand.txt'), stand.join('\n'));
console.log(meshes.length, 'meshes', (at / 1e6).toFixed(0), 'MB');
