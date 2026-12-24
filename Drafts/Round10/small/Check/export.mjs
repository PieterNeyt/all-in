// Writes the rooms of the castle and the models that the tiny rooms use as plain numbers, so that the real setup can run on them outside Unity.
import * as W from '../../../../AgentScripts/trailer/world.mjs';
import fs from 'fs';
import os from 'os';
import path from 'path';
import { names } from './geo.mjs';
const out = path.join(os.tmpdir(), 'smallrooms'), blob = fs.openSync(path.join(out, 'meshes.bin'), 'w'), meshes = [], known = new Map();
let at = 0;
const half = h => { const e = h >> 10 & 31, f = h & 1023; return (h & 32768 ? -1 : 1) * (e ? 2 ** (e - 15) * (1 + f / 1024) : 2 ** -14 * f / 1024); }, sizes = [4, 2, 1, 1, 2, 2, 1, 1, 2, 2, 4, 4];
const texts = new Map();
function part(file, id) {
    if (!texts.has(file)) { const all = new Map(); for (const p of fs.readFileSync(file, 'latin1').split(/^--- !u!43 &/m).slice(1)) all.set(/^-?\d+/.exec(p)[0], p); texts.set(file, all); }
    return texts.get(file).get(id);
}
function mesh(m) {
    const key = m.file + m.id;
    if (known.has(key)) return known.get(key);
    const p = m.file && part(m.file, m.id);
    if (!p) { known.set(key, -1); return -1; }
    const count = +/m_VertexCount: (\d+)/.exec(p)[1], wide = /m_IndexFormat: 1/.test(p), index = Buffer.from(/m_IndexBuffer: (\w*)/.exec(p)[1], 'hex');
    const channels = [...p.slice(p.indexOf('m_Channels:')).matchAll(/- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)/g)].map(c => c.slice(1).map(Number));
    const data = Buffer.from(/_typelessdata: (\w*)/.exec(p)[1], 'hex'), strides = [], starts = [];
    for (const [s, o, f, d] of channels) if (d & 15) strides[s] = Math.max(strides[s] ?? 0, o + sizes[f] * (d & 15));
    let q = 0;
    for (let s = 0; s < strides.length; s++) { strides[s] = (strides[s] ?? 0) + 3 & ~3; starts[s] = q; q = q + strides[s] * count + 15 & ~15; }
    const read = (c, i, k) => { const [s, o, f, d] = channels[c]; if (k >= (d & 15)) return c === 3 && k === 3 ? 1 : 0; const w = starts[s] + strides[s] * i + o; return f === 0 ? data.readFloatLE(w + k * 4) : f === 1 ? half(data.readUInt16LE(w + k * 2)) : f === 2 ? data[w + k] / 255 : f === 3 ? data.readInt8(w + k) / 127 : f === 5 ? data.readInt16LE(w + k * 2) / 32767 : data.readUInt16LE(w + k * 2) / 65535; };
    const v = new Float32Array(count * 18);
    for (let i = 0; i < count; i++) { let w = i * 18; for (const [c, n] of [[0, 3], [1, 3], [3, 4], [4, 4], [6, 4]]) for (let k = 0; k < n; k++) v[w++] = read(c, i, k); }
    const all = wide ? new Uint32Array(index.buffer.slice(index.byteOffset, index.byteOffset + index.length)) : Uint32Array.from(new Uint16Array(index.buffer.slice(index.byteOffset, index.byteOffset + index.length)));
    let lods = [...p.matchAll(/m_IndexStart: (\d+)\s+m_IndexCount: (\d+)/g)].map(x => [+x[1], +x[2]]);
    if (!lods.length) lods = [[0, all.length]];
    fs.writeSync(blob, Buffer.from(v.buffer)); fs.writeSync(blob, Buffer.from(all.buffer));
    meshes.push({ at, count, index: all.length, lods });
    at += v.byteLength + all.byteLength;
    known.set(key, meshes.length - 1);
    return meshes.length - 1;
}
const scene = fs.readFileSync(path.join(W.project, 'Assets/Scenes/Castle.unity'), 'latin1');
// World boxes come from geo.mjs; here they are needed on their own objects.
const boxes = JSON.parse(fs.readFileSync(path.join(out, 'all.json'), 'utf8'));
const node = n => ({ name: n.name, t: n.t, r: n.r, s: n.s, on: n.active, mesh: n.mesh && n.shown !== undefined ? mesh(n.mesh) : -1, shown: n.shown ? 1 : 0, kids: n.kids.map(node) });
const roots = W.load('Assets/Scenes/Castle.unity'), rooms = names.filter(n => n !== 'Dining hall').map(n => ({ ...node(roots.find(r => r.name === n)), boxes: boxes[n].boxes }));
const text = ['TinyRooms.cs', 'SmallRoomsSetup.cs'].map(f => { try { return fs.readFileSync('../Assets/Editor/Models/' + f, 'utf8'); } catch { return ''; } }).join('');
const models = [...new Set([...text.matchAll(/Prop\("([^"]+)"/g)].map(m => m[1]))].map(m => node(W.load(`Assets/Models/${m}.prefab`)[0]));
fs.writeFileSync(path.join(out, 'world.json'), JSON.stringify({ meshes, rooms, models }));
console.log(rooms.length, 'rooms', models.length, 'models', meshes.length, 'meshes', (at / 1e6).toFixed(0), 'MB');
