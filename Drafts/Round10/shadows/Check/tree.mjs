// Reads a scene or prefab as Unity saved it: lamps and everything that is drawn, in its place, with the triangles of every level. Nothing runs, nothing is changed.
import fs from 'fs'; import path from 'path';
export const ROOT = process.env.HOTEL ?? 'C:/Users/neytp/UnityProjects/Hotel';
const guids = new Map();
(function walk(d) { for (const e of fs.readdirSync(d, { withFileTypes: true })) { const p = d + '/' + e.name; if (e.isDirectory()) walk(p); else if (/\.(prefab|asset)\.meta$/.test(e.name)) guids.set(/guid: (\w+)/.exec(fs.readFileSync(p, 'utf8'))[1], p.slice(0, -5)); } })(ROOT + '/Assets');
const nums = (b, k, names, d) => { const m = new RegExp(`\\s${k}: \\{([^}]*)\\}`).exec(b); if (!m) return d; const o = Object.fromEntries(m[1].split(',').map(p => p.trim().split(': '))); return [...names].map(n => +o[n]); };
const N = (b, k, d) => { const m = new RegExp(`\\s${k}: (-?[\\d.e+-]+)`).exec(b); return m ? +m[1] : d; };
const R = (b, k) => { const m = new RegExp(`\\s${k}: \\{fileID: (-?\\d+)(?:, guid: (\\w+))?`).exec(b); return m ? { id: m[1], guid: m[2] } : { id: '0' }; };
const Q = (a, b) => [a[3]*b[0]+a[0]*b[3]+a[1]*b[2]-a[2]*b[1], a[3]*b[1]+a[1]*b[3]+a[2]*b[0]-a[0]*b[2], a[3]*b[2]+a[2]*b[3]+a[0]*b[1]-a[1]*b[0], a[3]*b[3]-a[0]*b[0]-a[1]*b[1]-a[2]*b[2]];
export const turn = (q, v) => { const [x, y, z, w] = q, tx = 2*(y*v[2]-z*v[1]), ty = 2*(z*v[0]-x*v[2]), tz = 2*(x*v[1]-y*v[0]); return [v[0]+w*tx+y*tz-z*ty, v[1]+w*ty+z*tx-x*tz, v[2]+w*tz+x*ty-y*tx]; };
const texts = new Map(), wanted = [1, 4, 224, 23, 33, 137, 108, 1001];
function parse(file) {
    if (texts.has(file)) return texts.get(file);
    const objs = [];
    for (const part of fs.readFileSync(file, 'latin1').replace(/\r/g, '').split(/^--- /m).slice(1)) { const h = /^!u!(\d+) &(-?\d+)( stripped)?/.exec(part); if (h && wanted.includes(+h[1])) objs.push({ t: +h[1], id: h[2], stripped: !!h[3], b: part }); }
    texts.set(file, objs); return objs;
}
const mix = (a, b) => ((BigInt(a) ^ BigInt(b)) & 0x7fffffffffffffffn).toString();
const base = new Map();
const copyOf = x => ({ ...x, p: x.p && [...x.p], q: x.q && [...x.q], s: x.s && [...x.s] });
function make(file) {
    if (base.has(file)) return new Map([...base.get(file)].map(([k, x]) => [k, copyOf(x)]));
    const all = new Map(), later = [], filters = [];
    for (const o of parse(file)) {
        if (o.stripped) continue; const b = o.b;
        if (o.t === 1) all.set(o.id, { k: 'go', name: (/m_Name: (.*)/.exec(b) || [])[1]?.trim().replace(/^'(.*)'$/, '$1') || '', on: N(b, 'm_IsActive', 1) });
        else if (o.t === 4 || o.t === 224) all.set(o.id, { k: 'tr', go: R(b, 'm_GameObject').id, up: R(b, 'm_Father').id, p: nums(b, 'm_LocalPosition', 'xyz'), q: nums(b, 'm_LocalRotation', 'xyzw'), s: nums(b, 'm_LocalScale', 'xyz') });
        else if (o.t === 23) all.set(o.id, { k: 'look', go: R(b, 'm_GameObject').id, on: N(b, 'm_Enabled', 1), cast: N(b, 'm_CastShadows', 1), force: N(b, 'm_ForceMeshLod', -1) });
        else if (o.t === 137) { const m = R(b, 'm_Mesh'); all.set(o.id, { k: 'look', skin: 1, go: R(b, 'm_GameObject').id, on: N(b, 'm_Enabled', 1), cast: N(b, 'm_CastShadows', 1), force: N(b, 'm_ForceMeshLod', -1), mesh: m.id + '|' + (m.guid ? guids.get(m.guid) : file) }); }
        else if (o.t === 33) { const m = R(b, 'm_Mesh'); all.set(o.id, { k: 'mesh', go: R(b, 'm_GameObject').id, mesh: m.id + '|' + (m.guid ? guids.get(m.guid) : file) }); }
        else if (o.t === 108) all.set(o.id, { k: 'lamp', go: R(b, 'm_GameObject').id, on: N(b, 'm_Enabled', 1), type: N(b, 'm_Type'), range: N(b, 'm_Range'), power: N(b, 'm_Intensity'), angle: N(b, 'm_SpotAngle'), shadow: +/m_Shadows:\s+m_Type: (\d)/.exec(b)[1] });
        else later.push(o);
    }
    for (const o of later) {
        const f = guids.get(R(o.b, 'm_SourcePrefab').guid); if (!f?.endsWith('.prefab')) continue;
        const inner = make(f), parent = R(o.b, 'm_TransformParent').id, fix = id => id === '0' ? '0' : mix(o.id, id);
        const gone = new Set(((/m_RemovedComponents:([\s\S]*?)m_AddedGameObjects/.exec(o.b) || [''])[0].match(/fileID: (-?\d+), guid/g) || []).map(m => /-?\d+/.exec(m)[0]));
        for (const m of o.b.matchAll(/- target: \{fileID: (-?\d+),[^}]*\}\s+propertyPath: (\S+)\s+value: ?(.*)/g)) {
            const x = inner.get(m[1]); if (!x) continue; const a = /^m_Local(Position|Rotation|Scale)\.(\w)/.exec(m[2]);
            if (a && x.k === 'tr') x[{ Position: 'p', Rotation: 'q', Scale: 's' }[a[1]]]['xyzw'.indexOf(a[2])] = +m[3];
            else if (m[2] === 'm_Name') x.name = m[3].trim(); else if (m[2] === 'm_IsActive' || m[2] === 'm_Enabled') x.on = +m[3];
            else if (m[2] === 'm_CastShadows') x.cast = +m[3]; else if (m[2] === 'm_ForceMeshLod') x.force = +m[3];
            else if (m[2] === 'm_Shadows.m_Type') x.shadow = +m[3]; else if (m[2] === 'm_Range') x.range = +m[3]; else if (m[2] === 'm_Intensity') x.power = +m[3];
        }
        for (const [id, x] of inner) { if (gone.has(id)) continue; if (x.go) x.go = fix(x.go); if (x.k === 'tr') x.up = x.up === '0' ? parent : fix(x.up); if (x.as) x.as = fix(x.as); all.set(fix(id), x); }
    }
    for (const o of parse(file)) if (o.stripped) { const s = R(o.b, 'm_CorrespondingSourceObject').id, i = R(o.b, 'm_PrefabInstance').id; if (i !== '0' && all.has(mix(i, s)) && !all.has(o.id)) all.set(o.id, { k: 'same', as: mix(i, s) }); }
    const real = id => { let x = all.get(id); while (x?.k === 'same') { id = x.as; x = all.get(id); } return id; };
    for (const x of all.values()) { if (x.go) x.go = real(x.go); if (x.up) x.up = real(x.up); }
    base.set(file, all); return make(file);
}
const meshes = new Map(), files = new Map();
export function meshOf(key) {
    if (meshes.has(key)) return meshes.get(key);
    const [id, file] = key.split('|'); let made = null;
    if (file && file !== 'undefined') {
        if (!files.has(file)) { const text = fs.readFileSync(file, 'latin1'), at = new Map(); for (const m of text.matchAll(/^--- !u!43 &(-?\d+)/gm)) at.set(m[1], m.index); files.set(file, { text, at }); }
        const { text, at } = files.get(file);
        if (at.has(id)) {
            const t = text.slice(at.get(id), at.get(id) + 40000000), end = t.indexOf('\n--- '), b = end < 0 ? t : t.slice(0, end);
            const c = nums(b, 'm_Center', 'xyz'), e = nums(b, 'm_Extent', 'xyz');
            const head = b.slice(0, b.indexOf('m_IndexBuffer')), full = [...head.matchAll(/indexCount: (\d+)/g)].reduce((s, m) => s + m[1] / 3, 0);
            const lod = b.slice(b.indexOf('m_MeshLodInfo')), subs = [...lod.matchAll(/m_IndexCount: (\d+)|indexCount: (\d+)/gi)].map(m => (m[1] ?? m[2]) / 3);
            made = { c, e, full, subs, name: /m_Name: (.*)/.exec(b)[1], lod: lod.slice(0, 900) };
        }
    }
    meshes.set(key, made); return made;
}
export function load(name) {
    const all = make(`${ROOT}/Assets/${name}`), trOf = new Map(), meshOn = new Map(), seen = new Map();
    for (const [id, x] of all) { if (x.k === 'tr') trOf.set(x.go, id); if (x.k === 'mesh') meshOn.set(x.go, x.mesh); }
    const world = id => {
        if (seen.has(id)) return seen.get(id); const t = all.get(id), g = all.get(t.go), u = t.up !== '0' && all.get(t.up) ? world(t.up) : null, on = g ? !!g.on : true; let w;
        if (!u) w = { p: t.p, q: t.q, s: t.s, on, path: g?.name ?? '?' };
        else { const v = turn(u.q, t.p.map((k, i) => k * u.s[i])); w = { p: u.p.map((k, i) => k + v[i]), q: Q(u.q, t.q), s: u.s.map((k, i) => k * t.s[i]), on: u.on && on, path: u.path + '/' + (g?.name ?? '?') }; }
        seen.set(id, w); return w;
    };
    const lamps = [], looks = [];
    for (const x of all.values()) {
        if (x.k !== 'lamp' && x.k !== 'look') continue; const id = trOf.get(x.go); if (!id) continue; const w = world(id), one = { ...x, ...w, active: w.on && !!x.on, name: w.path.split('/').pop() };
        if (x.k === 'lamp') lamps.push(one); else { const m = x.mesh ?? meshOn.get(x.go); one.info = m && meshOf(m); if (one.info) looks.push(one); }
    }
    return { lamps, looks };
}
