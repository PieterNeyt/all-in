// Makes Assets/Resources/Demon moves.bytes from the downloaded clips: node make.mjs <folder with style100 and wolf> <out> [seconds from, per clip name]
import fs from 'fs'; import { bvh, fk, add, sub, mul, dot, len, cross, norm } from './lib.mjs'; import { glb } from './glb.mjs';
const [, , source, out] = process.argv, Strides = 4, PerStride = 32, N = Strides * PerStride, Deg = 180 / Math.PI;
const mid = (a, b) => mul(add(a, b), 0.5), avg = a => a.reduce((x, y) => x + y, 0) / a.length;
const mirror = p => [-p[0], p[1], p[2]];
// One pose as places in metres in Unity's handedness.
const Names = { neck: 'Neck', head: 'Head', headEnd: 'HeadEnd', sh: ['LeftShoulder', 'RightShoulder'], el: ['LeftElbow', 'RightElbow'], wr: ['LeftWrist', 'RightWrist'], hp: ['LeftHip', 'RightHip'], kn: ['LeftKnee', 'RightKnee'], an: ['LeftAnkle', 'RightAnkle'], to: ['LeftToe', 'RightToe'] };
function poses(b) { const all = []; for (let f = 0; f < b.n; f++) { const P = fk(b, f).P, g = n => mirror(mul(P[n], 0.01)), o = {}; for (const [k, n] of Object.entries(Names)) o[k] = Array.isArray(n) ? n.map(g) : g(n); all.push(o); } return all; }
const smooth = (a, r) => a.map((_, i) => { let s = 0, w = 0; for (let k = -r; k <= r; k++) { const j = i + k; if (j < 0 || j >= a.length) continue; const g = Math.exp(-4.5 * k * k / r / r); s += a[j] * g; w += g; } return s / w; });
const turnY = (p, a) => { const c = Math.cos(a), s = Math.sin(a); return [p[0] * c - p[2] * s, p[1], p[0] * s + p[2] * c]; };
const yawOf = v => Math.atan2(v[0], v[2]) * Deg, pitchOf = v => -Math.atan2(v[1], Math.hypot(v[0], v[2])) * Deg;
// The turn of a body with this up and this right, as Quaternion.Euler(x, y, z) of Unity: Y, then X, then Z.
function euler(up, right) { up = norm(up); const f = norm(cross(right, up)), r = cross(up, f); return [Math.asin(Math.max(-1, Math.min(1, -f[1]))) * Deg, Math.atan2(f[0], f[2]) * Deg, Math.atan2(r[1], up[1]) * Deg]; }
const near = d => ((d + 540) % 360 + 360) % 360 - 180;

function channels(o, base, floor, leg, arm) {
  const hips = mid(o.hp[0], o.hp[1]), body = sub(hips, base), torso = euler(sub(o.neck, hips), norm(add(norm(sub(o.sh[1], o.sh[0])), mul(norm(sub(o.hp[1], o.hp[0])), 0.35))));
  const c = [body[0] / leg, (hips[1] - floor.ankle) / leg, body[2] / leg, ...torso];
  const up = norm(sub(o.headEnd, o.head)); c.push(Math.atan2(up[2], up[1]) * Deg, 0, -Math.atan2(up[0], up[1]) * Deg);
  for (let i = 0; i < 2; i++) c.push(...mul(sub(o.wr[i], o.sh[i]), 1 / arm));
  for (let i = 0; i < 2; i++) c.push(...mul(sub(o.el[i], o.sh[i]), 1 / arm));
  for (let i = 0; i < 2; i++) { const foot = sub(o.to[i], o.an[i]); c.push(Math.max(0, o.to[i][1] - floor.toe) / leg, near(yawOf(foot)), (o.an[i][0] - hips[0]) / leg, pitchOf(foot) - floor.pitch); }
  return c;
}
const lengths = o => ({ leg: avg([0, 1].map(i => len(sub(o.kn[i], o.hp[i])) + len(sub(o.an[i], o.kn[i])))), arm: avg([0, 1].map(i => len(sub(o.el[i], o.sh[i])) + len(sub(o.wr[i], o.el[i])))) });
const floorOf = all => { const a = all.flatMap(o => o.an.map(p => p[1])).sort((x, y) => x - y), pick = a[Math.floor(a.length * 0.15)]; const flat = all.flatMap(o => [0, 1].filter(i => Math.abs(o.an[i][1] - pick) < 0.012).map(i => pitchOf(sub(o.to[i], o.an[i])))).sort((x, y) => x - y); return { ankle: pick, toe: all.flatMap(o => o.to.map(p => p[1])).sort((x, y) => x - y)[Math.floor(all.length * 0.2)], pitch: flat[flat.length >> 1] }; };
const at = (rows, f) => { const i = Math.max(0, Math.min(rows.length - 2, Math.floor(f))), u = f - i; return rows[i].map((x, k) => x + (rows[i + 1][k] - x) * u); };
// The end runs into the beginning.
function close(rows, last, from) { const d = last.map((x, k) => x - rows[0][k]); return rows.map((r, i) => i < from ? r : r.map((x, k) => { const t = (i - from) / (rows.length - from); return x - d[k] * t * t * (3 - 2 * t); })); }

function walk(name) {
  const b = bvh(`${source}/style100/${name}.bvh`), all = poses(b), fps = 1 / b.dt, { leg, arm } = lengths(all[100]), first = Math.round(7 * fps), last = b.n - Math.round(4 * fps), floor = floorOf(all.slice(first, last));
  const X = smooth(all.map(o => mid(...o.hp)[0]), 45), Z = smooth(all.map(o => mid(...o.hp)[2]), 45), pace = X.map((x, i) => i ? Math.hypot(x - X[i - 1], Z[i] - Z[i - 1]) * fps : 0), course = X.map((x, i) => i ? Math.atan2(x - X[i - 1], Z[i] - Z[i - 1]) : 0);
  const usual = avg(pace.slice(first, last));
  // When a foot stands.
  const stands = [0, 1].map(i => { const s = all.map((o, f) => { if (!f || f + 1 >= all.length) return true; const d = sub(all[f + 1].to[i], all[f - 1].to[i]); return Math.hypot(d[0], d[2]) * fps / 2 < 0.22 * usual + 0.12 && o.to[i][1] < floor.toe + 0.05; }); for (let r = 0; r < 2; r++) for (let f = 1, from = 0; f < s.length; f++) if (s[f] !== s[f - 1]) { if (f - from < 5) for (let k = from; k < f; k++) s[k] = !s[k]; from = f; } return s; });
  const lifts = [0, 1].map(i => stands[i].map((x, f) => f && !x && stands[i][f - 1] ? f : 0).filter(f => f > first && f < last)), lands = (i, f) => { while (!stands[i][f] && f < b.n - 1) f++; return f; };
  let best;
  let skew = 0;
  const pose = f => { const a = course[f] + skew, base = [X[f], 0, Z[f]]; const o = {}; for (const [k, p] of Object.entries(all[f])) o[k] = Array.isArray(p[0]) ? p.map(q => turnY(sub(q, base), a)) : turnY(sub(p, base), a); return channels(o, [0, 0, 0], floor, leg, arm); };
  for (let k = 0; k + Strides < lifts[0].length; k++) {
    const L = lifts[0].slice(k, k + Strides + 1), R = L.slice(0, -1).map((f, s) => lifts[1].find(x => x > f + 2 && x < L[s + 1])); if (R.some(x => !x)) continue;
    const T = L.slice(1).map((f, s) => f - L[s]), bend = Math.max(...[...Array(9)].map((_, q) => Math.abs(near((course[Math.round(L[0] + (L[Strides] - L[0]) * q / 8)] - course[L[0]]) * Deg)))), a = pose(L[0]), z = pose(L[Strides]);
    const miss = a.reduce((m, x, c) => m + Math.abs(x - z[c]) * (c < 3 || c > 8 && c < 21 || c % 4 == 1 ? 40 : 1), 0), uneven = (Math.max(...T) - Math.min(...T)) / avg(T) * 60, slow = Math.max(0, usual - avg(pace.slice(L[0], L[Strides]))) / usual * 150;
    const cost = bend * 4 + miss + uneven + slow; if (!best || cost < best.cost) best = { cost, L, R, bend, miss, T };
  }
  const { L, R } = best, rows = [], raw = [];
  // Whoever ran in a curve looks aside; only who drags a leg is meant to be crooked.
  if (!name.startsWith('Drag')) { const seen = []; for (let f = L[0]; f < L[Strides]; f++) seen.push(pose(f)[4]); skew = avg(seen) / Deg; }
  for (let f = L[0]; f <= L[Strides] + 1; f++) raw.push(pose(f));
  for (let s = 0; s < Strides; s++) for (let k = 0; k < PerStride; k++) rows.push(at(raw, L[s] - L[0] + (L[s + 1] - L[s]) * k / PerStride));
  const gone = avg([...Array(Strides)].map((_, s) => Math.hypot(X[L[s + 1]] - X[L[s]], Z[L[s + 1]] - Z[L[s]]))), seconds = (L[Strides] - L[0]) / fps;
  const beats = [...Array(Strides)].map((_, s) => { const t = L[s + 1] - L[s]; return [0, (R[s] - L[s]) / t, 0, 0, (lands(0, L[s]) - L[s]) / t, (lands(1, R[s]) - R[s]) / t, 0, 0]; });
  console.log(name.padEnd(20), 'at', (L[0] / fps).toFixed(1), 's', 'stride', (gone / leg).toFixed(2), 'leg', 'speed', (gone * Strides / seconds).toFixed(2), 'beat', (seconds / Strides).toFixed(2), 's, bends', best.bend.toFixed(0), 'miss', best.miss.toFixed(0), 'right', beats.map(x => x[1].toFixed(2)).join(' '), 'air', beats.map(x => x[4].toFixed(2) + '/' + x[5].toFixed(2)).join(' '));
  return { name, stride: gone / leg, speed: gone * Strides / seconds / Math.sqrt(9.81 * leg), seconds, beats, rows: close(rows, raw[L[Strides] - L[0]], N - PerStride) };
}

function stand(name) {
  const b = bvh(`${source}/style100/${name}.bvh`), all = poses(b), fps = 1 / b.dt, { leg, arm } = lengths(all[100]);
  let from = 0, least = 1e9; const span = Math.round(8 * fps);
  // The eight seconds in which he stays most in his place.
  for (let f = Math.round(6.5 * fps); f + span < b.n - 3 * fps; f += 6) { const m = Math.max(...[0, 0.25, 0.5, 0.75, 1].map(q => { const d = sub(mid(...all[Math.round(f + span * q)].hp), mid(...all[f].hp)); return Math.hypot(d[0], d[2]); })); if (m < least) (least = m, from = f); }
  const part = all.slice(from, from + span + 1), floor = floorOf(part), base = [0, 1, 2].map(k => avg(part.map(o => mid(...o.hp)[k]))), a = Math.atan2(...(v => [v[0], v[2]])(cross([...Array(3)].map((_, k) => avg(part.map(o => sub(o.hp[1], o.hp[0])[k]))), [0, 1, 0])));
  const pose = o => { const q = {}; for (const [k, p] of Object.entries(o)) q[k] = Array.isArray(p[0]) ? p.map(x => turnY(sub(x, [base[0], 0, base[2]]), a)) : turnY(sub(p, [base[0], 0, base[2]]), a); return channels(q, [0, 0, 0], floor, leg, arm); };
  const raw = part.map(pose), rows = [...Array(N)].map((_, k) => at(raw, span * k / N));
  console.log(name.padEnd(20), 'at', (from / fps).toFixed(1), 's, stands, moves', least.toFixed(2));
  return { name, stride: 0, speed: 0, seconds: 8, beats: [...Array(Strides)].map(() => Array(8).fill(0)), rows: close(rows, raw[span], N - PerStride) };
}

function gallop(name) {
  const g = glb(`${source}/wolf/a.glb`), M = 512, raw = [], S = ['L', 'R'];
  for (let k = 0; k <= M; k++) { const { P } = g.pose(name, (k % M) / M), q = n => mirror(P[n]), two = n => S.map(s => q(n + '.' + s)); const hp = two('BackLeg'), sh = two('FrontUpperLeg'); raw.push({ neck: mid(...sh), head: q('Neck2'), headEnd: q('Head'), sh, el: two('FrontLowerLeg'), wr: S.map(s => q('FrontLowerLeg.' + s + '_end')), hp, kn: two('BackUpperLeg'), an: S.map(s => q('BackLowerLeg.' + s + '_end')), to: S.map(s => q('FFB.' + s)) }); }
  // It gallops on the spot: a paw that is on the floor goes back, and in the air it comes forward.
  const leg = 1.6, arm = 1.25, low = [0.27, 0.3];
  const ups = ['an', 'wr'].flatMap((k, j) => [0, 1].map(i => { const up = raw.map(o => o[k][i][1]), least = Math.min(...up); let lift, land; for (let f = 0; f < M; f++) { const on = x => up[(x + M) % M] < least + 0.05; if (on(f - 1) && !on(f)) lift = f / M; if (!on(f - 1) && on(f)) land = f / M; } return { lift, air: (land - lift + 1) % 1 }; }));
  const zero = ups[0].lift, floor = { ankle: Math.min(...raw.flatMap(o => o.an.map(p => p[1]))), pitch: 0, toe: Math.min(...raw.flatMap(o => o.to.map(p => p[1]))) };
  const rows = [...Array(N)].map((_, k) => channels(raw[Math.round((k / PerStride + zero) * M) % M], [0, 0, 0], floor, leg, arm));
  // A back that lies has no left and right to lean to.
  rows.forEach((r, k) => { const o = raw[Math.round((k / PerStride + zero) * M) % M], b = sub(o.neck, mid(...o.hp)); [r[3], r[4], r[5]] = [Math.atan2(b[2], b[1]) * Deg, 0, 0]; });
  const beat = [...ups.map(u => (u.lift - zero + 1) % 1), ...ups.map(u => u.air)];
  console.log(name.padEnd(20), 'lifts, air', beat.map(x => x.toFixed(2)).join(' '));
  return { name, stride: 3, speed: 1.6, seconds: 0.54 * Strides, beats: [...Array(Strides)].map(() => beat), rows };
}

const clips = [...['Stiff_FW', 'DragLeftLeg_FW', 'OnToesCrouched_FW', 'Dinosaur_FW', 'Stiff_FR', 'DragLeftLeg_FR', 'Zombie_FR', 'Dinosaur_FR', ].map(walk), ...['Stiff_ID', 'DragLeftLeg_ID', 'OnToesCrouched_ID', 'Dinosaur_ID'].map(stand), gallop('Gallop')];
for (const c of clips) {
  // Of the head only how it nods and tilts.
  for (const k of [6, 8]) { const m = avg(c.rows.map(r => r[k])); c.rows.forEach(r => r[k] -= m); }
  const m = [...Array(29)].map((_, k) => avg(c.rows.map(r => r[k])).toFixed(k > 2 && k < 9 ? 0 : 2)); console.log(c.name.padEnd(20), 'hips', m.slice(0, 3).join(' '), 'body', m.slice(3, 6).join(' '), 'hands', m.slice(9, 15).join(' '), 'feet', m.slice(21).join(' '));
}
const degrees = k => k >= 3 && k < 9 || k >= 21 && (k - 21) % 4 % 2 === 1, size = 4 + clips.length * (12 + Strides * 8 * 4 + N * 29 * 2), o = Buffer.alloc(size); let p = o.writeInt32LE(clips.length);
for (const c of clips) { for (const x of [c.stride, c.speed, c.seconds, ...c.beats.flat()]) p = o.writeFloatLE(x, p); for (const r of c.rows) r.forEach((x, k) => p = o.writeInt16LE(Math.max(-32767, Math.min(32767, Math.round(x * (degrees(k) ? 100 : 10000)))), p)); }
fs.writeFileSync(out, o); console.log(size, 'bytes');
