// Measures the finished film, not the plan: every text, every cut and everybody who has to be in the picture. Stops with an error when one thing is wrong.
// check.mjs <ffmpeg> <film.mp4> <folder of the shots> [pictures in which one drawn picture stands: 1 for a recording, 6 for the animatic]
import fs from 'fs';
import path from 'path';
import { spawn, spawnSync } from 'child_process';
import { shots, lines, cards, duration } from './plan.mjs';

const [ffmpeg, film, folder, held = '1'] = process.argv.slice(2), Held = +held, W = 1920, H = 1080, wrong = [], said = [];
const Safe = [192, 108, 1728, 972], Edge = 0.012, w = 160, h = 90;
const at = s => [Math.round(s.start * 60), Math.round(s.end * 60)], bad = text => wrong.push(text);

async function* pictures(file, from, count, wide, high, more = '') {
    const p = spawn(ffmpeg, ['-loglevel', 'error', '-i', file, '-vf', `trim=start_frame=${from}:end_frame=${from + count},setpts=PTS-STARTPTS,scale=${wide}:${high}:flags=area${more}`, '-fps_mode', 'passthrough', '-f', 'rawvideo', '-pix_fmt', 'gray', '-'], { stdio: ['ignore', 'pipe', 'inherit'] });
    let rest = Buffer.alloc(0), size = wide * high;
    for await (const part of p.stdout) { rest = Buffer.concat([rest, part]); while (rest.length >= size) { yield rest.subarray(0, size); rest = rest.subarray(size); } }
}

// ---- The file itself ----
const probe = JSON.parse(spawnSync(path.join(path.dirname(ffmpeg), 'ffprobe'), ['-v', 'error', '-show_entries', 'stream=codec_type,width,height,start_time,avg_frame_rate,nb_frames,has_b_frames', '-of', 'json', film]).stdout);
const video = probe.streams.find(s => s.codec_type === 'video'), total = Math.round(duration * 60);
if (video.width !== W || video.height !== H || video.avg_frame_rate !== '60/1' || +video.nb_frames !== total) bad(`The film is ${video.width}x${video.height}, ${video.avg_frame_rate}, ${video.nb_frames} frames; wanted ${W}x${H}, 60/1, ${total}.`);
if (+video.start_time !== 0 || +video.has_b_frames) bad(`The picture starts at ${video.start_time} and not at 0, so the first pictures are doubled.`);

// ---- Cuts ----
const seen = [];
for await (const p of pictures(film, 0, total, w, h)) seen.push(Uint8Array.from(p));
if (seen.length !== total) bad(`Only ${seen.length} pictures come out of the film.`);
const light = p => p.reduce((a, b) => a + b, 0) / p.length, apart = (a, b) => { let d = 0; for (let i = 0; i < a.length; i++) d += Math.abs(a[i] - b[i]); return d / a.length; };
// How much two pictures look alike, whatever the lamps do: 1 is the same.
function alike(a, b) { const ma = light(a), mb = light(b); let ab = 0, aa = 0, bb = 0; for (let i = 0; i < a.length; i++) { const x = a[i] - ma, y = b[i] - mb; ab += x * y; aa += x * x; bb += y * y; } return ab / Math.sqrt(aa * bb || 1); }
for (const s of shots) {
    // Where he breaks it is dark around him, and he jerks: there it is only wrong when nothing is seen or when it really cuts.
    const [from, to] = at(s), breaks = s.cast.some(a => a.reel.speed), dark = p => breaks ? Math.max(...p) < 40 : light(p) < 3, same = breaks ? 0.3 : 0.55;
    if (s.set === 'Card') continue;
    for (let f = from; f < to; f++) if (dark(seen[f]) && f / 60 - s.start < s.darkFrom) { bad(`${s.name}: black at frame ${f}.`); break; }
    for (let f = from + Held; f < to; f++) if (!s.jolts && f / 60 - s.start < s.darkFrom && alike(seen[f - Held], seen[f]) < same) bad(`${s.name}: another picture jumps in at frame ${f} (${alike(seen[f - Held], seen[f]).toFixed(2)}).`);
    // The film has exactly the first and the last picture of the shot, once, next to the cut.
    const file = path.join(folder, s.name + '.mp4'), own = [];
    for await (const p of pictures(file, 0, to - from, w, h)) own.push(Uint8Array.from(p));
    if (own.length !== to - from) bad(`${s.name} has ${own.length} pictures, wanted ${to - from}.`);
    const spoken = f => lines.some(l => f / 60 >= l.start - 0.02 && f / 60 < l.start + l.stays + 0.02);
    for (let i = 0; i < own.length; i++) if (!spoken(from + i) && apart(own[i], seen[from + i]) > 2.5) { bad(`${s.name}: frame ${from + i} of the film is not frame ${i} of the shot.`); break; }
    const steps = own.slice(Held).map((p, i) => apart(own[i], p)), usual = [...steps].sort((a, b) => a - b)[steps.length >> 1];
    if (usual > 0.25) for (const [name, i] of [['first', 0], ['last', steps.length - 1]]) if (steps[i] === 0) bad(`${s.name}: its ${name} picture stands still, the others move.`);
    if (from && alike(seen[from - 1], seen[from]) > 0.97 && !['Card'].includes(shots[shots.indexOf(s) - 1].set)) bad(`${s.name} looks the same as the shot before it: that is no cut.`);
}

// ---- Who has to be in the picture ----
for (const s of shots.filter(s => s.set !== 'Card')) {
    const { moments } = JSON.parse(fs.readFileSync(path.join(folder, s.name + '.json'), 'utf8')), frames = at(s)[1] - at(s)[0];
    if (moments.at(-1).frame < frames - Held) bad(`${s.name}: nobody was measured at the end.`);
    for (const { who, from, to } of s.watch) {
        const mine = moments.filter(m => m.frame / 60 >= from - 1e-6 && m.frame / 60 <= to + 1e-6);
        const out = mine.filter(m => { const b = m.boxes.find(b => b.who === who)?.head; return !b || b[0] < Edge || b[1] < Edge || b[2] > 1 - Edge || b[3] > 1 - Edge; });
        if (out.length) bad(`${s.name}: the head of ${who} is cut off by the edge from frame ${out[0].frame} to ${out.at(-1).frame}, ${out.length} of ${mine.length}.`);
        const small = Math.min(...mine.map(m => { const b = m.boxes.find(b => b.who === who)?.head ?? [0, 0, 0, 0]; return b[3] - b[1]; }));
        if (small < 0.03) bad(`${s.name}: the head of ${who} is only ${(small * 100).toFixed(1)}% of the picture high.`);
    }
    if (s.runsOut) said.push(`${s.name} ends while something moves, on purpose: ${s.runsOut}.`);
}

// ---- Text, in the pictures of the film at their real size ----
const box = (p, isText) => { const xs = new Int32Array(W), ys = new Int32Array(H); let n = 0; for (let y = 0, i = 0; y < H; y++) for (let x = 0; x < W; x++, i++) if (isText(p[i], i)) { xs[x]++; ys[y]++; n++; } const first = a => a.findIndex(v => v > 1), last = a => a.findLastIndex(v => v > 1); return { n, b: [first(xs), first(ys), last(xs), last(ys)] }; };
function judge(name, words, found, until) {
    const most = Math.max(...found.map(f => f.n)), whole = found.filter(f => f.n > most * 0.85), stands = whole.length / 60, needs = 0.7 + words * 0.25, lastSeen = found.findLastIndex(f => f.n > most * 0.02);
    if (!most) return bad(`${name}: no text was found.`);
    const b = whole.reduce((a, { b }) => [Math.min(a[0], b[0]), Math.min(a[1], b[1]), Math.max(a[2], b[2]), Math.max(a[3], b[3])], [W, H, 0, 0]);
    if (b[0] < Safe[0] || b[1] < Safe[1] || b[2] > Safe[2] || b[3] > Safe[3]) bad(`${name}: the text is at ${b}, outside the safe area ${Safe}.`);
    if (stands < needs) bad(`${name}: ${words} words stand whole for ${stands.toFixed(2)} s, wanted ${needs.toFixed(2)}.`);
    if (lastSeen > until - 3) bad(`${name}: the text is still there at the cut.`);
    said.push(`${name}: at ${b.join(', ')}, whole for ${stands.toFixed(2)} s (needs ${needs.toFixed(2)}), gone ${((until - 1 - lastSeen) / 60).toFixed(2)} s before the cut.`);
    return b;
}
for (const [name, rows] of Object.entries(cards)) {
    const s = shots.find(s => s.name === name), [from, to] = at(s), found = [];
    for await (const p of pictures(film, from, to - from, W, H)) found.push(box(p, v => v > 64));
    judge(name, rows.join(' ').split(' ').length + (name.endsWith('title') ? 2 : 0), found, to - from);
}
for (const l of lines) {
    const s = shots.find(s => l.start >= s.start && l.start < s.end), [from, to] = at(s), found = [], shot = pictures(path.join(folder, s.name + '.mp4'), 0, to - from, W, H)[Symbol.asyncIterator]();
    for await (const p of pictures(film, from, to - from, W, H)) { const bare = (await shot.next()).value; found.push(box(p, (v, i) => v > 170 && v - bare[i] > 45)); }
    const b = judge(`"${l.text}"`, l.text.split(' ').length, found, to - from);
    const { moments } = JSON.parse(fs.readFileSync(path.join(folder, s.name + '.json'), 'utf8'));
    for (const m of moments.filter(m => m.frame / 60 + s.start >= l.start && m.frame / 60 + s.start < l.start + l.stays)) for (const { who, head } of m.boxes)
        if (b && head && head[0] * W < b[2] && head[2] * W > b[0] && head[1] * H < b[3] && head[3] * H > b[1]) { bad(`"${l.text}" stands over the head of ${who} at frame ${m.frame}.`); break; }
}
console.log(said.join('\n'));
if (wrong.length) { console.log(`\nWRONG:\n${wrong.join('\n')}`); process.exit(1); }
console.log('\nEvery text and every cut is right.');
