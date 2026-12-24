// Writes the rooms of a scene as plain numbers: every drawn part with its mesh, place, shadow and room, the lamps and the ways through.
// node read.mjs <scene file> <out folder>. Only reads the project.
import fs from 'fs';
import path from 'path';
import * as W from '../../../../AgentScripts/trailer/world.mjs';

const [scene, out] = process.argv.slice(2);
fs.mkdirSync(out, { recursive: true });
const guids = new Map();
(function walk(d) { for (const e of fs.readdirSync(d, { withFileTypes: true })) { const p = path.join(d, e.name); if (e.isDirectory()) walk(p); else if (/\.(prefab|asset|cs|mat)\.meta$/.test(e.name)) guids.set(/guid: (\w+)/.exec(fs.readFileSync(p, 'utf8'))[1], p.slice(0, -5)); } })(path.join(W.project, 'Assets'));

const num = (t, k, n) => { const m = new RegExp(`${k}: \\{([^}]*)\\}`).exec(t); const o = Object.fromEntries(m[1].split(',').map(p => p.trim().split(': '))); return n.split('').map(c => +o[c]); };
const val = (t, k) => { const m = new RegExp(`^\\s+${k}: (-?[\\d.e+-]+)`, 'm').exec(t); return m ? +m[1] : 0; };
const ref = (t, k) => { const m = new RegExp(`${k}: \\{fileID: (-?\\d+)(?:, guid: (\\w+))?`).exec(t); return m && m[1] !== '0' ? { id: m[1], guid: m[2] } : null; };
const files = new Map();
function parts(file) {
    if (files.has(file)) return files.get(file);
    const text = fs.readFileSync(file, 'latin1'), all = [], re = /^--- !u!(\d+) &(-?\d+)( stripped)?/gm;
    let last = null;
    const end = to => { if (last) { last.text = text.slice(last.from, to); all.push(last); } };
    for (let m; (m = re.exec(text));) { end(m.index); last = { type: +m[1], id: m[2], stripped: !!m[3], from: m.index }; }
    end(text.length);
    files.set(file, all);
    return all;
}
// As in world.mjs, but with everything that hangs on an object.
function tree(file) {
    const all = parts(file), nodes = new Map(), objects = new Map(), comps = new Map(), instances = new Map(), roots = [];
    for (const p of all) if (p.type === 1 && !p.stripped) objects.set(p.id, { name: (/m_Name: (.*)/.exec(p.text)?.[1] ?? '').trim().replace(/^'(.*)'$/, '$1'), active: /m_IsActive: 1/.test(p.text), layer: val(p.text, 'm_Layer'), still: val(p.text, 'm_StaticEditorFlags'), t: [0, 0, 0], r: [0, 0, 0, 1], s: [1, 1, 1], kids: [], up: null, scripts: [] });
    for (const p of all) if (p.type === 1001) {
        const source = guids.get(ref(p.text, 'm_SourcePrefab')?.guid);
        if (!source?.endsWith('.prefab')) continue;
        const own = tree(source), re = /- target: \{fileID: (-?\d+), guid: \w+,\s*type: 3\}\s*propertyPath: (.*)\s*value: ?(.*)/g;
        for (let m; (m = re.exec(p.text));) {
            const key = m[2].trim(), value = m[3].trim(), n = own.nodes.get(m[1]) ?? own.objects.get(m[1]) ?? own.comps.get(m[1]);
            if (!n) continue;
            const c = /^m_Local(Position|Rotation|Scale)\.(\w)$/.exec(key);
            if (c) n[{ Position: 't', Rotation: 'r', Scale: 's' }[c[1]]]['xyzw'.indexOf(c[2])] = +value;
            else if (key === 'm_Name') n.name = value;
            else if (key === 'm_IsActive') n.active = value === '1';
            else if (key === 'm_StaticEditorFlags') n.still = +value;
            else if (key === 'm_CastShadows' && n.look) n.look.cast = +value;
            else if (key === 'm_Enabled' && n.look) n.look.on = +value;
        }
        for (const m of p.text.matchAll(/m_RemovedGameObjects:([\s\S]*?)m_Added/g)) for (const g of m[1].matchAll(/fileID: (-?\d+), guid/g)) { const n = own.objects.get(g[1]); if (n) n.active = false; }
        instances.set(p.id, { own, up: ref(p.text, 'm_TransformParent') });
    }
    for (const p of all) {
        if (!p.stripped) continue;
        const inst = instances.get(ref(p.text, 'm_PrefabInstance')?.id), src = ref(p.text, 'm_CorrespondingSourceObject');
        if (!inst || !src) continue;
        if (p.type === 4 && inst.own.nodes.get(src.id)) nodes.set(p.id, inst.own.nodes.get(src.id));
        if (p.type === 1 && inst.own.objects.get(src.id)) objects.set(p.id, Object.assign(inst.own.objects.get(src.id), { isOf: true }));
    }
    for (const p of all) if ((p.type === 4 || p.type === 224) && !p.stripped) {
        const n = objects.get(ref(p.text, 'm_GameObject')?.id);
        if (!n) continue;
        [n.t, n.r, n.s] = [num(p.text, 'm_LocalPosition', 'xyz'), num(p.text, 'm_LocalRotation', 'xyzw'), num(p.text, 'm_LocalScale', 'xyz')];
        n.father = ref(p.text, 'm_Father')?.id; n.own = true;
        nodes.set(p.id, n);
    }
    for (const p of all) if (!p.stripped && [23, 33, 108, 114].includes(p.type)) {
        const n = objects.get(ref(p.text, 'm_GameObject')?.id);
        if (!n) continue;
        comps.set(p.id, n);
        if (p.type === 33) { const m = ref(p.text, 'm_Mesh'); n.mesh = m && { id: m.id, file: m.guid ? guids.get(m.guid) : file }; }
        else if (p.type === 23) n.look = { on: val(p.text, 'm_Enabled'), cast: val(p.text, 'm_CastShadows'), lod: val(p.text, 'm_ForceMeshLod'), mat: path.basename(guids.get(/m_Materials:\s+- \{fileID: -?\d+, guid: (\w+)/.exec(p.text)?.[1]) ?? '?') };
        else if (p.type === 108) n.lamp = { on: val(p.text, 'm_Enabled'), type: val(p.text, 'm_Type'), range: val(p.text, 'm_Range'), angle: val(p.text, 'm_SpotAngle'), power: val(p.text, 'm_Intensity'), shadow: +(/m_Shadows:\s+m_Type: (\d)/.exec(p.text)?.[1] ?? 0) };
        else { const s = guids.get(ref(p.text, 'm_Script')?.guid); if (s?.endsWith('.cs')) n.scripts.push({ type: path.basename(s, '.cs'), on: val(p.text, 'm_Enabled'), text: p.type === 114 && /Door|Fixed|Moving|Room$/.test(path.basename(s, '.cs')) ? p.text : null, id: p.id }); }
    }
    const hang = (n, up) => { if (up) { n.up = up; up.kids.push(n); } else roots.push(n); };
    for (const n of new Set(objects.values())) if (n.own) hang(n, n.father && n.father !== '0' ? nodes.get(n.father) : null);
    for (const i of instances.values()) for (const n of i.own.roots) hang(n, i.up ? nodes.get(i.up.id) : null);
    return { roots, nodes, objects, comps };
}

const blob = [], meshes = [], known = new Map();
let at = 0;
function mesh(m) {
    const key = m.file + m.id;
    if (known.has(key)) return known.get(key);
    const made = m.file && fs.existsSync(m.file) && W.meshOf(m);
    let which = -1;
    if (made) {
        const text = parts(m.file).find(p => p.id === m.id).text;
        let lods = [...text.matchAll(/m_IndexStart: (\d+)\s+m_IndexCount: (\d+)/g)].map(x => [+x[1], +x[2]]);
        if (!lods.length) lods = [[0, made.tri.length]];
        const place = Buffer.from(Float32Array.from(made.place).buffer), tri = Buffer.from(Uint32Array.from(made.tri).buffer), min = [1e9, 1e9, 1e9], max = [-1e9, -1e9, -1e9];
        for (let i = 0; i < made.place.length; i++) { min[i % 3] = Math.min(min[i % 3], made.place[i]); max[i % 3] = Math.max(max[i % 3], made.place[i]); }
        blob.push(place, tri);
        which = meshes.length;
        meshes.push({ at, count: made.place.length / 3, index: made.tri.length, lods: lods.flat(), min, max });
        at += place.length + tri.length;
    }
    known.set(key, which);
    return which;
}
const { roots } = tree(path.resolve(scene)), rooms = [], looks = [], lamps = [], scripts = [], ports = [], leaves = [];
const one = [1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0];
(function go(kids, m, room, trail, on, above) {
    for (const n of kids) {
        const w = W.times(m, W.matrix(n.t, n.r, n.s)), way = trail + '/' + n.name, isOn = on && n.active, mine = [...above, ...n.scripts.map(s => s.type)];
        let own = room;
        const script = n.scripts.find(s => s.type === 'Room');
        if (script) {
            own = rooms.length;
            const b = /Bounds:\s+m_Center: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}\s+m_Extent: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}/.exec(script.text);
            rooms.push({ name: n.name, m: w, middle: b ? b.slice(1, 4).map(Number) : [0, 0, 0], half: b ? b.slice(4, 7).map(Number) : [0, 0, 0] });
        }
        for (const s of n.scripts) scripts.push({ type: s.type, room: own, on: isOn && s.on ? 1 : 0 });
        if (n.mesh && n.look) { const k = mesh(n.mesh); if (k >= 0) looks.push({ name: n.name, way, room: own, mesh: k, m: w, on: isOn && n.look.on ? 1 : 0, cast: n.look.cast, lod: n.look.lod, mat: n.look.mat, still: n.still ? 1 : 0, scripts: [...new Set(mine)].filter(s => !['Room', 'RoomLight', 'Unease', 'Gait'].includes(s)).join(' ') }); }
        if (n.lamp) lamps.push({ name: n.name, way, room: own, m: w, isOn: isOn && n.lamp.on ? 1 : 0, ...n.lamp });
        if (/^(Previous|Next|Hall|Left|Right|UpperLeft|UpperRight)$/.test(n.name) && own >= 0) ports.push({ name: n.name, room: own, m: w });
        if (n.name.startsWith('Leaf')) leaves.push({ way, room: own, m: w });
        go(n.kids, w, own, way, isOn, mine);
    }
})(roots, one, -1, '', true, []);
fs.writeFileSync(path.join(out, 'meshes.bin'), Buffer.concat(blob));
fs.writeFileSync(path.join(out, 'scene.json'), JSON.stringify({ meshes, rooms, looks, lamps, scripts, ports, leaves }));
console.log(path.basename(scene), rooms.length, 'rooms', looks.length, 'parts', lamps.length, 'lamps', meshes.length, 'meshes', (at / 1e6).toFixed(0), 'MB');
