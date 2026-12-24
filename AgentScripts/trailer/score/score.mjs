// The whole sound of the trailer: node score.mjs <plan.json> <project> <folder with the voices> <out.wav>
// Every sound hangs on a shot, by a word in its name, and on what moves in that shot. A shot that is left out takes its sounds with it.
import fs from 'fs';
import path from 'path';
import { fileURLToPath } from 'url';
import { Rate, Track, bend, hall, read, write } from './kit.mjs';

const [planned, root, voices, made] = process.argv.slice(2), plan = JSON.parse(fs.readFileSync(planned, 'utf8'));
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

// ---- The orchestra. All of it was once played in a room.
const Players = {
    piano: [['Piano G2', 43.08], ['Piano G4', 67.08], ['Piano C5', 72.06]], box: [['Glockenspiel G', 91.08]], plucked: [['Bass plucked', 27.95], ['Cello plucked D', 49.96], ['Cello plucked A', 56.95], ['Cello plucked E', 63.97]],
    bass: [['Bass short 1', 37.99], ['Bass short 2', 37.96]], cello: [['Cello short 1', 49.96], ['Cello short 2', 50.02]],
};
const play = (at, player, note, db, how = {}) => {
    const near = Math.min(...Players[player].map(p => Math.abs(p[1] - note))), all = Players[player].filter(p => Math.abs(p[1] - note) < near + 0.2), [name, is] = all[cues.length % all.length];
    put(at, name, db, { hits: true, wet: 0.35, isTune: true, ...how, rate: 2 ** ((note - is) / 12) });
};
// The motive: D, F, A and then the wrong one, half a tone too low. It opens on the first quiet cuts, runs down on the card, climbs under the run and stands whole under the name.
const Motive = [62, 65, 69, 68];

// The drum of a whole orchestra, the same at half speed for what is below it with the overtones that a small speaker can play, and a skin.
function hit(at, db, how = {}) {
    put(at, 'Drum huge', db, { hits: true, wet: 0.4, ...how });
    put(at, 'Drum huge', db - 3, { hits: true, wet: 0.1, rate: 0.5, low: 160, drive: 2, ...how });
    put(at, 'Drum skin 1', db - 6, { hits: true, wet: 0.4, rate: 0.7, ...how });
}
// It falls away under the floor.
const drop = (at, db, how = {}) => put(at, 'Drum huge', db, { hits: true, wet: 0, rate: t => between(0.75, 0.22, t / 1.6), low: 190, drive: 5, out: 0.6, ...how });
// Brass, slowed down and bent until it snarls.
function brass(at, note, db, long) {
    for (const [name, is, side, less] of [['Tuba', 49.96, -0.3, 0], ['Tuba low', 39.03, 0.3, 3], ['Trombone', 50.02, 0.5, 2], ['Trombone low', 39, -0.5, 4]])
        put(at, name, db - less, { rate: 2 ** ((note - is) / 12), long, into: 0.015, out: long * 0.6, drive: 2.5, low: 2600, wet: 0.4, side });
}
// Everything grows towards one moment and is gone in it.
function rise(from, at, db) {
    put(at, 'Cymbal grows', db - 4, { peaks: true, till: at, wet: 0.3 });
    put(from, 'Violins tremble', db, { rate: t => between(0.9, 1.35, t / (at - from)), into: at - from, till: at, wet: 0.35, side: 0.3 });
    put(from, 'Violins tremble', db - 3, { rate: t => between(0.95, 1.43, t / (at - from)), from: 0.7, into: at - from, till: at, wet: 0.35, side: -0.4 });
    put(from, 'Cello trembles', db - 2, { rate: t => between(0.5, 0.75, t / (at - from)), into: at - from, till: at, wet: 0.2 });
}
const heart = (at, db) => [0, 0.27].forEach((later, i) => put(at + later, 'Drum soft', db - 3 * i, { hits: true, rate: i ? 0.66 : 0.58, low: 260, drive: 2.5, wet: 0.05 }));
const breathes = (at, db, how = {}) => put(at, 'Snore', db, { rate: 0.52, low: 2400, into: 0.15, out: 0.4, wet: 0.12, ...how });
const paws = (at, db, how = {}) => { put(at, 'Drum skin 2', db, { hits: true, rate: 0.75, low: 900, wet: 0.2, ...how }); put(at, 'Demon step 1', db - 5, { hits: true, high: 500, wet: 0.2, ...how }); };

// ---- One man breathes. Then there is somebody behind him.
shot('skeleton', s => {
    put(s.start + 0.02, 'Breathing close 3', -24, { side: 0.25, wet: 0.05 });
    walk(s, 'Driver', 0.42, (t, i) => { put(t, `Step stone ${i % 4 + 1}`, -31, { hits: true, side: 0.2 }); put(t + 0.05, `Turn twitch ${i % 2 + 1}`, -33, { side: 0.3, rate: 1.2, high: 700 }); });
    walk(s, 'Nerd', 0.78, (t, i) => put(t, `Step stone ${i % 4 + 1}`, -25 - i, { hits: true, side: -0.35, rate: 1.1 }));
    walk(s, 'Demon', 0.75, (t, i) => put(t, `Real heels ${i % 2 + 1}`, -28 + i * 2, { hits: true, long: 0.45, rate: 0.7, wet: 0.5, side: -0.1 }));
    breathes(s.start + 1.35, -20, { side: -0.15 });
    put(s.start + 0.7, 'Drum rubbed long', -21, { rate: 0.6, from: 1, into: 1.6, till: s.end, drive: 2, wet: 0.3 });
    rise(s.start + 0.9, s.end, -21);
});
// ---- He stands there and smiles. The first notes; the last one is wrong, and then there is nothing at all.
shot('stare', s => {
    hit(s.start, -13); put(s.start, 'Gong', -19, { hits: true, rate: 0.5, low: 700, wet: 0.4 });
    put(s.start, 'Bed hall dread', -34, { long: 4, into: 0.3, wet: 0 });
    put(s.start + 0.3, 'Violins tremble', -34, { rate: 1.5, into: 0.8, long: s.long + 0.5, out: 0.8, wet: 0.5 });
    play(s.start + 0.5, 'piano', Motive[0], -22); play(s.start + 1, 'piano', Motive[1], -22);
});
shot('smile', s => {
    play(s.start, 'piano', Motive[2], -20); play(s.start + 0.5, 'piano', Motive[3], -19);
    hush(s.end - 0.5, s.end);
});
// ---- They think that it is a job: a crooked waltz, one leg shorter than the other, plucked.
{
    const first = find('loot'), next = find('cupboard'), Beat = 0.5, beats = Math.round((next.start - first.start) / Beat);
    const Merry = [74, 78, 81, 80, 81, 78, 76, 79, 83, 82, 83, 79, 81, 78, 74, 73, 74, 78], Chords = [[38, 57, 62], [38, 57, 62], [40, 59, 64], [35, 59, 62], [38, 57, 62], [33, 57, 61]];
    for (let i = 0; i < beats; i++) {
        const at = first.start + i * Beat, chord = Chords[Math.floor(i / 3) % 6], third = i % 3;
        if (third === 0) play(at, 'plucked', chord[0], -20, { side: -0.2, wet: 0.2 });
        else if (i % 6 !== 5) chord.slice(1).forEach(n => play(at + 0.02 * third, 'plucked', n, -26, { side: third * 0.6 - 0.9, wet: 0.2 }));
        play(at, 'box', Merry[i % Merry.length] + 12, -29, { side: 0.25 }); play(at, 'piano', Merry[i % Merry.length], -27, { side: 0.15 });
    }
    put(first.start, 'Coins ring 1', -24, { side: 0.3 }); put(first.start, 'Drum short', -19, { hits: true });
}
shot('parade', s => {
    walk(s, 'Tourist', 0.3, (t, i) => put(t, `Step wood ${i % 4 + 1}`, -25, { hits: true, side: -0.2, rate: 1.15 }));
    walk(s, 'Bro', 0.42, (t, i) => put(t, `Step wood ${i % 4 + 1}`, -22, { hits: true, side: 0.3, rate: 0.85 }));
    put(s.start + 0.4, 'Old floor creaks 1', -27, { long: 1, side: 0.2 });
});
shot('weld', s => { put(s.start, 'Weld hiss', -26, { into: 0.01, till: s.end, side: -0.2 }); put(s.start + 1.15, 'Old door creaks 3', -27, { till: s.end, side: 0.4, wet: 0.4 }); });
shot('clock', s => { walk(s, 'Nerd', 0.42, (t, i) => put(t, `Step stone ${i % 4 + 1}`, -24, { hits: true })); put(s.start, 'Clock gears', -26, { from: 2.6, till: s.end, high: 300 }); });
shot('gerald', s => {
    const [down, up] = s.basket.map(b => b.t), sold = s.props.find(p => p.model === 'Skeleton').off;
    put(s.start + down, 'Real chains 1', -23, { till: s.start + up + 0.2, side: 0.3 }); put(s.start + down, 'Rope creaks 1', -26, { from: 0.4, side: 0.3 });
    put(s.start + sold, 'Coins ring 1', -17, { side: 0.2 }); put(s.start + sold + 0.22, 'Coins ring 3', -20, { side: 0.35 });
});
// ---- Hold your breath: a heart, his steps, and what is deep under the floor. The leaf shuts and the scream is cut in two.
shot('cupboard', s => {
    const leaf = s.moves.find(m => m.name === 'Leaf').marks, grabs = s.start + leaf[0].t, shut = s.start + leaf.at(-1).t;
    put(s.start, 'Drum short', -17, { hits: true, rate: 0.7, wet: 0.5 });
    put(s.start + 0.2, 'Drum rubbed long', -31, { rate: 0.5, into: 2.5, till: grabs, low: 300, drive: 2.5, wet: 0.1 });
    for (let t = s.start + 0.5, i = 0; t < grabs - 0.3; i++, t += between(0.95, 0.55, (t - s.start) / (grabs - s.start))) heart(t, between(-30, -22, i / 5));
    put(s.start + 0.35, 'Breathing close 1', -29, { side: 0.1, wet: 0.02 }); put(s.start + 2.2, 'Breathing close 2', -29, { side: 0.1, wet: 0.02 });
    walk(s, 'Demon', 0.85, (t, i, z) => put(t, `Real heels ${i % 2 + 1}`, between(-29, -17, (z - 0.9) / 4.2), { hits: true, long: 0.5, rate: 0.62, drive: 1, side: between(-0.6, -0.2, (z - 0.9) / 4.2), wet: 0.35 }));
    breathes(s.start + s.who('Demon').marks.at(-1).t - 0.5, -20, { side: -0.3, till: grabs });
    rise(grabs - 1.4, grabs, -25);
    hit(grabs, -16, { till: shut }); put(grabs, 'Woman screams', -13, { from: 0.42, rate: 0.62, into: 0.01, till: shut, low: 3000, wet: 0.3 }); put(grabs, 'Chair falls 1', -20, { side: 0.3, till: shut });
    put(shut, 'Real door slams 1', -13, { hits: true, wet: 0.3 }); put(shut, 'Drum short', -13, { hits: true, drive: 1.5 });
});
shot('dragged', s => {
    hush(s.start - 0.02, s.start); put(s.start, 'Body dragged', -19, { from: 0.8, into: 0.02, till: s.end }); put(s.start + 0.1, 'Real chains 3', -27, { till: s.end, side: -0.2 });
    walk(s, 'Demon', 0.72, (t, i) => put(t, `Real heels ${i % 2 + 1}`, -21, { hits: true, long: 0.45, rate: 0.62, wet: 0.35 }));
    put(s.start, 'Bass bowed', -23, { rate: t => 0.9 - 0.03 * t, from: 2, into: 0.2, till: s.end + 0.3, drive: 1.2, wet: 0.35 });
});
shot('tied', s => {
    put(s.start + 0.05, 'Rope creaks 2', -21, { from: 0.3, side: 0.2 }); put(s.start + 0.35, 'Let loose 1', -21, { side: 0.3 }); put(s.start + 1.15, 'Rope creaks 3', -23, { from: 0.4, till: s.end, side: 0.3 });
    put(s.start + 0.4, 'Breathing close 4', -28, { side: -0.2, wet: 0.05 });
    Motive.forEach((n, i) => play(s.start + i * s.long / 4, 'plucked', n - 24, -21 - i));
});
// ---- Twelve. The tune runs down, every note later and flatter, and the clock stops it.
shot('twelve', s => {
    hit(s.start, -20);
    [0, 0.2, 0.44, 0.74].forEach((share, i) => { const at = s.start + share * s.long, note = Motive[i] - 0.25 * i; play(at, 'box', note + 24, -27); play(at, 'piano', note, -23); play(at, 'plucked', note - 24, -24); });
    put(s.start + 0.3, 'Clock gears', -28, { from: 0.4, till: s.end });
    put(s.end, 'Gong hard', -26, { isBack: true, long: 1.2, rate: 0.8, peaks: true, till: s.end });
});
shot('strike', s => {
    hit(s.start, -14); put(s.start, 'Clock strike', -16, { hits: true, wet: 0.4 }); put(s.start, 'Gong', -17, { hits: true, rate: 0.62, wet: 0.4 }); put(s.start, 'Piano low', -17, { hits: true, rate: 2 ** (2 / 12), wet: 0.4 }); put(s.start, 'Iron struck', -24, { hits: true, rate: 0.5, wet: 0.5 });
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
shot('still', s => { hush(s.start, s.start + 0.28); put(s.start + 0.3, 'Bed corridor dread', -36, { long: 5, into: 1, wet: 0 }); });
shot('neck', s => put(s.start + 0.1, 'Breathing close 2', -25, { rate: 0.7, wet: 0.1 }));
shot('ribs', s => put(s.start, 'Drum rubbed long', -22, { rate: 0.5, from: 1, into: 1, long: 3, drive: 3, wet: 0.2 }));
shot('jaw', s => { put(s.start + 0.1, 'Burble', -19, { rate: 0.6 }); put(s.end, 'Turn strings', -23, { peaks: true, wet: 0.4 }); });
// ---- Run. Drums and short strings, the motive on top, half a tone higher with every shot; the door ends it in one blow.
{
    const back = find('back') ?? find('run'), door = find('19 door'), shut = door.start + Math.max(...door.doors.map(d => d.shuts + d.takes)), end = shut - 0.12, Low = [0, 0, 1, 0, 0, 0, 6, 1];
    for (let i = 0; back.start + i / 8 < end; i++) {
        const at = back.start + i / 8, share = (at - back.start) / (end - back.start), up = plan.shots.filter(s => s.start > back.start + 0.01 && s.start <= at + 0.01).length, swell = between(-4, 0, share);
        if (i % 2 === 0) play(at, 'bass', 38 + up + Low[i / 2 % 8], -21 + swell, { wet: 0.15, long: 0.3 });
        play(at, 'cello', 50 + up + (i % 4 === 0 ? 12 : i % 2), -26 + swell * 1.5, { wet: 0.2, long: 0.25, side: i % 2 ? 0.4 : -0.3 });
        if (i % 4 === 0) { put(at, `Drum skin ${i / 4 % 2 + 1}`, -19 + swell, { hits: true, rate: 0.8, wet: 0.25 }); play(at, 'piano', Motive[i / 4 % 4] + up, -25 + swell, { wet: 0.4 }); }
        if (i % 8 === 6 || share > 0.6 && i % 4 === 2) put(at, 'Drum skin 2', -24 + swell, { hits: true, rate: 1.1, side: 0.3 });
    }
    for (const s of plan.shots) if (s.start >= back.start && s.start < shut) hit(s.start, -15, { till: s.start + 1 });
    rise(Math.max(back.start, shut - 2.2), end, -21);
    put(shut, 'Real door slams 2', -12, { hits: true }); put(shut, 'Great bang', -16, { hits: true, long: 0.6, wet: 0.1 }); hit(shut, -13); put(shut, 'Iron struck', -20, { rate: 0.7, hits: true });
    hush(shut + 0.42, find('scream').start);
}
shot('17 back', s => { put(s.start, 'Big roar', -13, { rate: 0.62, hits: true, drive: 1, wet: 0.35, long: 1.4 }); walk(s, 'Demon', 1.1, t => { paws(t, -17); paws(t + 0.09, -19); }); });
shot('18 run', s => {
    walk(s, 'Nerd', 1, (t, i) => put(t, `Step wood ${i % 4 + 1}`, -20, { hits: true, side: -0.35 })); walk(s, 'Tourist', 0.85, (t, i) => put(t, `Step wood ${i % 4 + 1}`, -21, { hits: true, side: 0.4, rate: 1.2 }));
    walk(s, 'Demon', 1.5, (t, i, z) => { const db = between(-25, -15, (z + 6.5) / 9); paws(t, db); paws(t + 0.09, db - 2); });
});
shot('19 door', s => {
    hush(s.start - 0.06, s.start);
    walk(s, 'Driver', 0.85, (t, i) => put(t, `Step wood ${i % 4 + 1}`, -20, { hits: true, rate: 0.8 }));
    walk(s, 'Demon', 1.6, (t, i, z) => { const db = between(-26, -14, (z + 16) / 9); paws(t, db, { wet: 0.5 }); paws(t + 0.09, db - 2, { wet: 0.5 }); });
    put(s.start + 0.6, 'Roar', -18, { rate: 0.6, wet: 0.6 });
});
// ---- It seemed over.
shot('scream', s => {
    const gone = s.end - 0.16, all = { till: gone, wet: 0.25 };
    put(s.start + 0.02, 'Turn scream long', -1, { ...all, into: 0.004, from: 0.03 }); put(s.start + 0.02, 'Beast screams', -7, { ...all, rate: 0.7, side: -0.4 }); put(s.start + 0.02, 'Woman screams', -7, { ...all, from: 0.42, rate: 0.85, side: 0.4 });
    put(s.start, 'Strings screech 2', -9, { ...all, from: 1.6 }); hit(s.start, -9, all); drop(s.start, -11, all);
    hush(gone, s.end);
});
// ---- The name, with the motive whole: brass under it, and the wrong note stays.
shot('title', s => {
    hit(s.start, -7); drop(s.start, -8); put(s.start, 'Gong hard', -14, { hits: true, rate: 0.5, wet: 0.4, out: 1 }); put(s.start, 'Piano low', -13, { hits: true, rate: 2 ** (2 / 12), wet: 0.4 });
    brass(s.start, 38, -13, 2.6); brass(s.start, 44, -19, 2.2);
    Motive.forEach((n, i) => { const at = s.start + 0.8 + i * 0.5; play(at, 'piano', n, i === 3 ? -18 : -19); play(at, 'box', n + 24, -28); });
    hush(s.end - 0.3, s.end);
});
// ---- One more: he hears nothing, we hear the fuse.
shot('dynamite', s => {
    const bang = s.end - 0.1;
    put(s.start, 'Bed hall', -36, { long: s.long, into: 0.05, wet: 0 });
    put(s.start, 'Fuse burns', -27, { rate: t => between(0.85, 1.25, t / s.long), into: s.long, till: bang, side: 0.25, wet: 0.1 }); put(s.start + 0.02, 'Fuse burns', -34, { from: 1, till: bang, side: 0.25, wet: 0.1 });
    put(s.start + 0.4, 'Old floor creaks 2', -28, { from: 0.1, long: 0.7, side: -0.3 });
    put(bang, 'Great bang', -9, { hits: true, wet: 0.35, drive: 1 }); hit(bang, -12); drop(bang, -13); put(bang + 0.25, 'Planks fall', -21, { out: 0.4 });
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
        const { side, wet: much, till, hits, peaks, isTune, ...bent } = how, one = bend(sound(name), bent), first = at - from - (hits ? one.onset : peaks ? one.top + 0.05 : 0);
        const sides = isTune ? one.sides.map(x => x.map((v, i) => v * (speaks(at + i / Rate) ? 0.45 : 1))) : one.sides;
        dry.add(first, sides, side, 1, till - from); wet.add(first, sides, side, much, till - from);
    }
    const rings = hall(wet.sides, 2.4, 3800), offset = Math.round(from * Rate), n = dry.sides[0].length;
    // The last 25 ms close the part, and the last half second the film.
    total.forEach((to, s) => { for (let i = 0; i < n && offset + i < to.length; i++) to[offset + i] = (dry.sides[s][i] + rings[s][i]) * Math.min(1, (n - i) / 1200, (to.length - offset - i) / (Rate / 2)); });
});
write(made, total);
fs.writeFileSync(made.replace(/\.wav$/, '.json'), JSON.stringify({ silences, cues: cues.map(c => ({ at: +c.at.toFixed(3), name: c.name, db: c.how.db })).sort((a, b) => a.at - b.at) }, null, 1));
console.log(`${plan.duration} seconds, ${cues.length} sounds, ${known.size} recordings, ${silences.length} silences`);
