// The noises of the trailer over its music: node score.mjs <plan.json> <project> <folder with the voices> <out.wav> <music.wav>
// Every sound hangs on a shot, by a word in its name, and on what moves in that shot. A shot that is left out takes its sounds with it.
import fs from 'fs';
import path from 'path';
import { fileURLToPath } from 'url';
import { Rate, Track, bend, hall, read, write } from './kit.mjs';

const [planned, root, voices, made, music] = process.argv.slice(2), plan = JSON.parse(fs.readFileSync(planned, 'utf8'));
const here = path.dirname(fileURLToPath(import.meta.url)), folders = [path.join(here, 'recordings'), ...['Assets/Sounds/Real', 'Assets/Sounds', 'Assets/Editor/Sounds/Recorded'].map(f => path.join(root, f)), voices];
const known = new Map(), cues = [], silences = [];

function sound(name) {
    if (!known.has(name)) {
        const folder = folders.find(f => fs.existsSync(path.join(f, name + '.wav')));
        if (!folder) throw new Error(`There is no sound ${name}.`);
        known.set(name, read(path.join(folder, name + '.wav')));
    }
    return known.get(name);
}
// how: see bend, and: side; wet, how much of the hall; hits, it comes up at exactly that moment; peaks, it is loudest at that moment; till, cut there; isTune, softer while somebody speaks.
const put = (at, name, db, how = {}) => cues.push({ at, name, how: { wet: 0.2, side: 0, till: Infinity, ...how, db } });
const hush = (from, to) => silences.push({ from, to });
const between = (a, b, share) => a + (b - a) * Math.min(1, Math.max(0, share));
const shot = (word, act) => plan.shots.filter(s => s.name.includes(word)).forEach(s => act({ ...s, long: s.end - s.start, who: name => s.cast.find(a => a.who === name) }));
const find = word => plan.shots.find(s => s.name.includes(word));

// A step every so many metres of the way that is walked.
function walk(s, who, stride, act) {
    const marks = s.who(who).marks;
    let gone = stride * 0.6, count = 0;
    for (let i = 1; i < marks.length; i++) {
        const a = marks[i - 1], b = marks[i], way = Math.hypot(b.x - a.x, b.z - a.z);
        for (; gone <= way; gone += stride) act(s.start + between(a.t, b.t, gone / way), count++, between(a.z, b.z, gone / way));
        gone -= way;
    }
}

// The drum of a whole orchestra, the same at half speed for what is below it with the overtones that a small speaker can play, and a skin.
function hit(at, db, how = {}) {
    put(at, 'Drum huge', db, { hits: true, wet: 0.4, ...how });
    put(at, 'Drum huge', db - 3, { hits: true, wet: 0.1, rate: 0.5, low: 160, drive: 2, ...how });
    put(at, 'Drum skin 1', db - 6, { hits: true, wet: 0.4, rate: 0.7, ...how });
}
// It falls away under the floor.
const drop = (at, db, how = {}) => put(at, 'Drum huge', db, { hits: true, wet: 0, rate: t => between(0.75, 0.22, t / 1.6), low: 190, drive: 5, out: 0.6, ...how });
const breathes = (at, db, how = {}) => put(at, 'Snore', db, { rate: 0.52, low: 2400, into: 0.15, out: 0.4, wet: 0.12, ...how });
const paws = (at, db, how = {}) => { put(at, 'Drum skin 2', db, { hits: true, rate: 0.75, low: 900, wet: 0.2, ...how }); put(at, 'Demon step 1', db - 5, { hits: true, high: 500, wet: 0.2, ...how }); };

// ---- He smiles, and that is all he does.
shot('01 smile', s => { put(s.start, 'Bed hall dread', -36, { long: s.long, into: 0.3, wet: 0 }); breathes(s.start + 1.0, -27, { till: s.end - 0.05 }); hush(s.end, find('stare').start); });
// ---- They think that it is a job.
shot('stare', s => { put(s.start, 'Hall door slams', -21, { hits: true, wet: 0.5 }); put(s.start, 'Bed hall', -36, { long: s.long, into: 0.1, wet: 0 }); });
shot('seven', s => put(s.start, 'Clock gears', -30, { from: 0.4, till: s.end }));
shot('parade', s => {
    walk(s, 'Tourist', 0.3, (t, i) => put(t, `Step wood ${i % 4 + 1}`, -26, { hits: true, side: -0.2, rate: 1.15 }));
    walk(s, 'Bro', 0.42, (t, i) => put(t, `Step wood ${i % 4 + 1}`, -24, { hits: true, side: 0.3, rate: 0.85 }));
    put(s.start + 0.6, 'Coins ring 1', -27, { side: 0.3 });
});
shot('06 clock', s => { walk(s, 'Nerd', 0.42, (t, i) => put(t, `Step stone ${i % 4 + 1}`, -25, { hits: true })); put(s.start, 'Clock gears', -27, { from: 2.6, till: s.end, high: 300 }); });
shot('skeleton', s => {
    walk(s, 'Driver', 0.42, (t, i) => { put(t, `Step stone ${i % 4 + 1}`, -28, { hits: true, side: 0.2 }); put(t + 0.05, `Turn twitch ${i % 2 + 1}`, -31, { side: 0.3, rate: 1.2, high: 700 }); });
    walk(s, 'Demon', 0.75, (t, i) => put(t, `Real heels ${i % 2 + 1}`, -26 + i, { hits: true, long: 0.45, rate: 0.7, wet: 0.5, side: -0.1 }));
    breathes(s.start + 1.0, -22, { side: -0.15 });
});
shot('rats', s => {
    for (let i = 0; i < 7; i++) put(s.start + i * 0.19, `Rat feet ${i % 4 + 1}`, -23, { side: i % 2 ? 0.5 : -0.5, till: s.end });
    [0.1, 0.55, 0.95].forEach((t, i) => put(s.start + t, `Rat squeaks ${i + 1}`, -21, { side: i - 1 }));
    walk(s, 'Demon', 0.75, (t, i) => put(t, `Real heels ${i % 2 + 1}`, -23 + i, { hits: true, long: 0.45, rate: 0.7, wet: 0.5 }));
});
shot('gerald', s => put(s.start, 'Bed hall', -38, { long: s.long, into: 0.1, wet: 0 }));
// ---- The mushroom. In front of every blow of the music it is silent.
shot('10 eats', s => {
    const bites = s.start + s.who('Bro').eats;
    put(s.start, 'Burble', -27, { rate: 0.75, till: s.end - 0.27, into: 0.05 });
    put(bites, 'Somebody chews 2', -20, { wet: 0.05, till: bites + 0.5 }); put(bites + 0.5, 'Trip swallow 2', -18, { wet: 0.05, till: s.end - 0.15 });
});
shot('10 wrong', s => { put(s.start, 'Trip room', -21, { long: s.long - 0.22, into: 0.2, till: s.end - 0.2 }); put(s.start + 0.5, 'Glass trembles 1', -25, { side: 0.4, till: s.end - 0.2 }); put(s.start + 0.2, 'Trip rubber 1', -24, { side: -0.4, till: s.end - 0.2 }); });
shot('19 roof', s => {
    const all = { till: s.end };
    put(s.start + 0.02, 'Planks crack 1', -15, all); put(s.start + 0.1, 'Slab sinks 2', -15, all); put(s.start + 0.2, 'Dust trickle', -20, { ...all, side: -0.3 });
    put(s.start + 1.52, 'Planks crack 3', -17, { ...all, rate: 0.8 }); put(s.start + 1.6, 'Castle moves', -16, all); put(s.start + 1.9, 'Gate groans', -17, { ...all, rate: 0.8 });
    // The first finger feels twice, then the whole hand.
    [2.05, 2.3].forEach(t => put(s.start + t, 'Slab sinks 1', -21, { ...all, hits: true, rate: 0.75, side: -0.2 }));
    put(s.start + 2.86, 'Slab sinks 1', -13, { ...all, hits: true, rate: 0.55 }); put(s.start + 2.88, 'Planks crack 1', -16, { ...all, rate: 0.7 }); put(s.start + 2.95, 'Dust trickle', -17, all);
    put(s.start + 0.6, 'Breath scared', -24, all);
    hush(s.end, find('hears').start);
});
// ---- He hears you. A heart, his steps, and then nothing until the leaf shuts.
shot('hears', s => { put(s.start + 0.9, 'Turn twitch 1', -24, { wet: 0.4 }); put(s.start + 1.0, 'Mask creaks 1', -25, { wet: 0.4 }); breathes(s.start + 1.1, -23); });
shot('cupboard', s => {
    const stands = s.start + 3.5, leaf = s.moves.find(m => m.name === 'Leaf').marks, shut = s.start + leaf.at(-1).t;
    put(s.start + 0.2, 'Breathing close 1', -28, { side: 0.1, wet: 0.02, till: stands });
    walk(s, 'Demon', 0.85, (t, i, z) => put(t, `Real heels ${i % 2 + 1}`, between(-28, -17, (z - 0.9) / 4.2), { hits: true, long: 0.5, rate: 0.62, drive: 1, side: between(-0.6, -0.2, (z - 0.9) / 4.2), wet: 0.35, till: stands }));
    hush(stands, s.start + 4.25);
    put(s.start + 4.26, 'Woman screams', -16, { from: 0.42, rate: 0.62, into: 0.01, till: shut, low: 3000, wet: 0.3 });
    put(shut, 'Real door slams 1', -15, { hits: true, wet: 0.3 });
});
shot('dragged', s => {
    put(s.start, 'Body dragged', -18, { from: 0.8, into: 0.02, till: s.end }); put(s.start + 0.1, 'Real chains 3', -27, { till: s.end, side: -0.2 }); put(s.start + 0.2, 'Muffled scream 1', -20, { side: 0.1 });
    walk(s, 'Demon', 0.72, (t, i) => put(t, `Real heels ${i % 2 + 1}`, -21, { hits: true, long: 0.45, rate: 0.62, wet: 0.35 }));
});
shot('tied', s => {
    put(s.start + 0.05, 'Rope creaks 2', -20, { from: 0.3, side: 0.2 }); put(s.start + 0.35, 'Let loose 1', -20, { side: 0.3 }); put(s.start + 1.15, 'Rope creaks 3', -22, { from: 0.4, till: s.end, side: 0.3 });
    put(s.start + 0.4, 'Breathing close 4', -27, { side: -0.2, wet: 0.05 });
});
// Every hour he screams, and every time louder.
shot('hours', s => {
    put(s.start, 'Clock gears', -22, { rate: t => between(1, 2.2, t / 2), long: 2 });
    [20, 21, 22, 23].forEach((hour, i) => put(s.start + 0.1 + i * 0.48, `Hour scream ${hour}`, -29 + i * 2.3, { side: i % 2 ? 0.4 : -0.4, till: s.start + 2, wet: 0.5 }));
    put(s.start + 2, 'Clock strike', -15, { hits: true, wet: 0.4 });
});
// ---- He changes. Bones and no music, on the seconds of the film of DemonTurn itself, so they lie right wherever it is cut.
const Turn = [[0.62, 'Turn twitch 1', -22], [1.02, 'Turn twitch 2', -20], [1.55, 'Turn neck 1', -15], [1.98, 'Turn neck 2', -15], [1.98, 'Turn mask', -18], [2.45, 'Turn spine', -15], [2.8, 'Turn ribs', -14], [3.55, 'Turn arm', -13], [3.8, 'Turn stretch', -17], [5.15, 'Turn jaw', -16], [5.35, 'Turn tear', -17], [5.72, 'Turn horns', -15], [6.42, 'Turn fall', -13]];
const Under = { 'Turn neck 1': 'Deep break 6', 'Turn neck 2': 'Deep break 3', 'Turn ribs': 'Deep break 1', 'Turn arm': 'Deep break 7', 'Turn jaw': 'Deep break 9', 'Turn horns': 'Wet break 1' };
for (const s of plan.shots) for (const reel of s.cast.map(a => a.reel).filter(r => r?.speed > 0)) for (const [film, name, db] of Turn) {
    const at = s.start + (film - reel.from) / reel.speed;
    if (at < s.start - 0.001 || at >= s.end) continue;
    put(at, name, db, { wet: 0.22 });
    if (Under[name]) { put(at, Under[name], db - 4, { hits: true, rate: 0.6, wet: 0.3 }); put(at, 'Drum short', db - 4, { hits: true, rate: 0.6, low: 220, drive: 2.5, wet: 0.1 }); }
}
// ---- Run.
shot('17 back', s => { put(s.start, 'Big roar', -16, { rate: 0.62, hits: true, drive: 1, wet: 0.35, long: 1.4 }); walk(s, 'Demon', 1.1, t => { paws(t, -17); paws(t + 0.09, -19); }); });
shot('18 run', s => {
    walk(s, 'Nerd', 1, (t, i) => put(t, `Step wood ${i % 4 + 1}`, -20, { hits: true, side: -0.35 })); walk(s, 'Tourist', 0.85, (t, i) => put(t, `Step wood ${i % 4 + 1}`, -21, { hits: true, side: 0.4, rate: 1.2 }));
    walk(s, 'Demon', 1.5, (t, i, z) => { const db = between(-25, -15, (z + 6.5) / 9); paws(t, db); paws(t + 0.09, db - 2); });
});
shot('18 bro', s => { walk(s, 'Bro', 0.95, (t, i) => put(t, `Step stone ${i % 4 + 1}`, -19, { hits: true })); put(s.start, 'Breath scared', -21, { till: s.end }); walk(s, 'Demon', 1.5, t => { paws(t, -18); paws(t + 0.09, -20); }); });
shot('18 hunts', s => { put(s.start, 'Roar', -16, { rate: 0.7, till: s.end + 0.2, wet: 0.3 }); walk(s, 'Demon', 1.2, t => { paws(t, -14); paws(t + 0.09, -16); }); walk(s, 'Driver', 0.85, (t, i) => put(t, `Turn twitch ${i % 2 + 1}`, -26, { rate: 1.2, high: 700 })); });
// ---- The door, and he is not in it.
shot('20 door', s => {
    const shut = s.start + Math.max(...s.doors.map(d => d.shuts + d.takes));
    walk(s, 'Bro', 0.95, (t, i) => put(t, `Step wood ${i % 4 + 1}`, -20, { hits: true, rate: 0.85 }));
    walk(s, 'Demon', 1.6, (t, i, z) => { const db = between(-25, -14, (z + 17) / 9); paws(t, db, { wet: 0.5 }); paws(t + 0.09, db - 2, { wet: 0.5 }); });
    put(s.start + 0.7, 'Roar', -18, { rate: 0.6, wet: 0.6 });
    put(shut, 'Real door slams 2', -14, { hits: true }); put(shut, 'Great bang', -16, { hits: true, long: 0.6, wet: 0.1 }); put(shut, 'Iron struck', -20, { rate: 0.7, hits: true });
    put(shut + 0.2, 'Wood knock 1', -20, { hits: true, till: shut + 0.5 }); put(shut + 0.34, 'Wood knock 2', -19, { hits: true, till: shut + 0.5 });
    hush(shut + 0.5, find('title').start);
});
shot('scream', s => {
    const gone = s.end - 0.05, all = { till: gone, wet: 0.25 };
    put(s.start + 0.02, 'Turn scream long', -1, { ...all, into: 0.004, from: 0.03 }); put(s.start + 0.02, 'Beast screams', -7, { ...all, rate: 0.7, side: -0.4 }); put(s.start + 0.02, 'Woman screams', -7, { ...all, from: 0.42, rate: 0.85, side: 0.4 });
    put(s.start, 'Strings screech 2', -9, { ...all, from: 1.6 }); hit(s.start, -9, all); drop(s.start, -11, all);
    hush(gone, plan.duration);
});
shot('title', s => { hit(s.start, -10); hush(s.end - 0.05, s.end); });
// ---- He is still outside.
shot('guys', s => {
    put(s.start + 0.02, 'Wood knock 3', -19, { hits: true }); put(s.start + 0.22, 'Wood knock 4', -18, { hits: true }); put(s.start + 0.42, 'Wood knock 1', -18, { hits: true });
    put(s.start, 'Bed hall', -36, { long: s.long, into: 0.05, wet: 0 });
    walk(s, 'Demon', 1.3, (t, i, z) => { const db = between(-30, -19, (z + 11.2) / 2.7); paws(t, db, { wet: 0.5 }); paws(t + 0.14, db - 2, { wet: 0.5 }); });
    put(s.start + 1.5, 'Demon breath', -22, { long: 1.45, into: 0.9, wet: 0.2 });
    hush(s.end, find('scream').start);
});
plan.lines.forEach((l, i) => put(l.start, `Voice ${i + 1}`, l.text.startsWith('Room') ? -22 : -18, { wet: 0.1 }));

// ---- The mix. Between two silences is a part with its own hall, so nothing rings on into a silence or out of it.
silences.sort((a, b) => a.from - b.from);
const total = [0, 1].map(() => new Float32Array(Math.round(plan.duration * Rate))), ends = [...silences.map(s => s.from), plan.duration], starts = [0, ...silences.map(s => s.to)];
const speaks = t => plan.lines.some(l => t > l.start - 0.1 && t < l.start + l.stays);
ends.forEach((end, part) => {
    const from = starts[part], dry = new Track(end - from), wet = new Track(end - from);
    for (const { at, name, how } of cues) {
        if (at < from - 0.001 || at > end + (how.peaks ? 0.001 : -0.001)) continue;
        const { side, wet: much, till, hits, peaks, ...bent } = how, one = bend(sound(name), bent), first = at - from - (hits ? one.onset : peaks ? one.top + 0.05 : 0);
        dry.add(first, one.sides, side, 1, till - from); wet.add(first, one.sides, side, much, till - from);
    }
    const rings = hall(wet.sides, 2.4, 3800), offset = Math.round(from * Rate), n = dry.sides[0].length;
    // The last 25 ms close the part, and the last half second the film.
    total.forEach((to, s) => { for (let i = 0; i < n && offset + i < to.length; i++) to[offset + i] = (dry.sides[s][i] + rings[s][i]) * Math.min(1, (n - i) / 1200, (to.length - offset - i) / (Rate / 2)); });
});
// The music steps back while somebody speaks, and is not there in a silence.
const played = read(music);
if (played.rate !== Rate) throw new Error('The music has to be 48 kHz.');
let duck = 1;
for (let i = 0; i < total[0].length; i++) {
    const isSilent = silences.some(s => i / Rate >= s.from && i / Rate < s.to);
    duck += ((isSilent ? 0 : speaks(i / Rate) ? 0.42 : 0.84) - duck) / (Rate * (isSilent ? 0.002 : 0.06));
    for (const s of [0, 1]) total[s][i] += (played.sides[s][i] ?? 0) * duck;
}
write(made, total);
fs.writeFileSync(made.replace(/\.wav$/, '.json'), JSON.stringify({ silences, cues: cues.map(c => ({ at: +c.at.toFixed(3), name: c.name, db: c.how.db })).sort((a, b) => a.at - b.at) }, null, 1));
console.log(`${plan.duration} seconds, ${cues.length} sounds, ${known.size} recordings, ${silences.length} silences`);
