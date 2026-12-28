// The trailer on paper: the only place where times, places, words and sounds stand. node plan.mjs writes plan.json, which the stage, the sound, the cards, the checks and trailer.sh read.
// A beat is a second, from 36.0 half a second. Places are metres in the room itself, as Unity sees them: x right, y up, z forward. Times inside a shot start at 0.
import fs from 'fs';
import path from 'path';
import { fileURLToPath } from 'url';

const here = path.dirname(fileURLToPath(import.meta.url));
let root = here;
while (!fs.existsSync(path.join(root, 'ProjectSettings/ProjectVersion.txt'))) root = path.dirname(root);
const v = ([x, y, z]) => ({ x, y, z });
// From and to of the camera, and where it is at the end.
const cam = (from, to, fov, more = {}) => ({ from: v(from), to: v(to), fromEnd: v(more.fromEnd ?? from), toEnd: v(more.toEnd ?? to), fov, fovEnd: more.fovEnd ?? fov, shake: more.shake ?? 0, roll: more.roll ?? 0, eyes: more.eyes ?? '', isEven: more.isEven ?? false });
// marks: [time, x, z, y, turn]; without a turn somebody looks where they go. look: a name, 'camera' or '', or [[time, name], ...].
// pose: Stand, Bed (on the back, the place is the head) or Dragged (on the back behind the hand of the demon). holds: a piece of loot, from and until when.
function turned(marks) {
    const way = (a, b) => a && b && Math.hypot(b[1] - a[1], b[2] - a[2]) > 1e-3 ? Math.atan2(b[1] - a[1], b[2] - a[2]) * 180 / Math.PI : null, out = [];
    // turns: in how many seconds, from the mark before. Whoever walks turns at once and then goes.
    marks.forEach((m, i) => { const [t, x, z, y = 0, turn] = m, walks = way(marks[i - 1], m) ?? (i === 0 ? way(m, marks[1]) : null), long = i ? t - marks[i - 1][0] : 0; out.push({ t, x, y, z, turn: +(turn ?? walks ?? out[i - 1]?.turn ?? 0).toFixed(1), turns: turn === undefined ? Math.min(0.25, long) : long }); });
    return out;
}
// Where the middle of it is from his feet, how it is turned, where the right hand is on it, how far the fingers go around it in degrees, and how far he leans for it. Measured by clash.mjs: it touches his hands and nothing else.
const grasp = (at, turned, hand, wraps, load) => ({ at: v(at), turned: v(turned), hand: v(hand), wraps, load });
const Grasps = {
    'Driver Skeleton': grasp([-0.2, 0.42, 0.59], [0, 0, 0], [0.17, 0.7, -0.05], 19, 0),
    'Nerd Golden clock': grasp([0, 0.3, 0.5], [0, 0, 0], [0.17, 1.0, 0], 0, 0),
    'Nerd Golden chair': grasp([0, 0.4, 0.55], [0, 0, 0], [0.233, 0.8, -0.26], 19, 0),
    'Nerd Welder': grasp([0, 0.95, 0.42], [0, 0, 0], [0.115, 0.17, 0], 0, 0),
    'Tourist Bust of the host': grasp([0, 0.6, 0.45], [0, 180, 0], [0.17, 0.22, 0.03], 14, 0),
    'Bro Golden chair': grasp([0, 0.4, 0.6], [0, 0, 0], [0.225, 0.8, -0.26], 19, 0),
};
const go = (who, marks, more = {}) => ({ who, pose: more.pose ?? 'Stand', holds: more.holds ?? '', holdsFrom: more.holdsFrom ?? 0, grasp: Grasps[who + ' ' + more.holds] ?? grasp([0, 0, 0], [0, 0, 0], [0, 0, 0], 0, 0), reaches: more.reaches ?? '', eats: more.eats ?? 0, frees: more.frees ?? '', rest: { at: v(more.rest?.at ?? [0, 0, 0]), turned: v(more.rest?.turned ?? [0, 0, 0]), takes: more.rest?.takes ?? 0 }, reel: more.reel ?? { from: 0, speed: 0 }, touches: (more.touches ?? []).map(v), reachesFrom: more.reachesFrom ?? 0, danger: more.danger ?? 0, mood: more.mood ?? 'Stares', crouch: more.crouch ?? 0, isHeadless: more.isHeadless ?? false,
    looks: (Array.isArray(more.look) ? more.look : [[0, more.look ?? '']]).map(([t, to]) => ({ t, to })), marks: turned(marks) });
const door = (room, name, opens, shuts = 99, more = {}) => ({ room, name, opens, shuts, takes: more.takes ?? 0.45, wide: more.wide ?? 84 });
// A part of the room that moves: its name, about where it is, and [time, shift, turned] from where it rests.
const move = (name, near, marks) => ({ name, near: v(near), marks: marks.map(([t, shift, turned = [0, 0, 0]]) => ({ t, shift: v(shift), turned: v(turned) })) });
const prop = (model, at, turn = [0, 0, 0], more = {}) => ({ model, at: v(at), turn: v(turn), on: more.on ?? 0, off: more.off ?? 99, hangsOn: more.hangsOn ?? '', big: more.big ?? 1 });
const light = (at, power, range, color = [1, 0.62, 0.32], more = {}) => ({ at: v(at), power, range, color: v(color), on: more.on ?? 0, off: more.off ?? 99, hangsOn: more.hangsOn ?? '' });
// From at to atEnd in the time of the shot; way is where the splinters go.
const spray = (at, way, speed, lasts, count, more = {}) => ({ at: v(at), atEnd: v(more.atEnd ?? at), way: v(way), speed, lasts, count, on: more.on ?? 0, off: more.off ?? 99 });
const ground = (low, high) => ({ low: v(low), high: v(high) });
const join = (room, port, to) => ({ room, port, to });
// faces: how strong the light is that falls on people only, 0 is none.
// jolts: the camera jerks so hard in the dark that check.mjs takes it for a cut; look at it yourself.
// darkFrom: from when the picture may be black.
// watch: whose head has to be whole in the picture, from when until when. runsOut: the cut comes on purpose while something still moves.
// dream: how far gone the picture is, from and to, as TripLook. roof: [time, second of TripFinale]; tilt: [time, degrees that the ceiling is open]; feels, grabs: when the first finger comes, and when they all take hold; worn: [time, strands that gave way].
const levels = (marks = []) => marks.map(([t, level]) => ({ t, level }));
const shot = (name, start, end, room, camera, more = {}) => ({ name, start, end, set: 'Night', room, camera, cast: more.cast ?? [], doors: more.doors ?? [], moves: more.moves ?? [], props: more.props ?? [], sparks: more.sparks ?? [], welds: more.welds ?? [], dream: { isOn: !!more.dream, from: more.dream?.[0] ?? {}, to: more.dream?.[1] ?? {} }, roof: levels(more.roof), tilt: levels(more.tilt), feels: more.feels ?? 0, grabs: more.grabs ?? 0, worn: levels(more.worn), mime: more.mime ?? '', grounds: more.grounds ?? [], sells: more.sells ?? '', sellsAt: more.sellsAt ?? 0, rats: (more.rats ?? []).map(r => ({ count: 1, from: 0, apart: 0.12, isScared: true, ...r, points: r.points.map(v) })), joins: more.joins ?? [], lights: more.lights ?? [], hides: more.hides ?? [], shows: more.shows ?? [],
    lamps: (more.lamps ?? [[0, 1]]).map(([t, level]) => ({ t, level })), basket: (more.basket ?? []).map(([t, height]) => ({ t, height })), watch: (more.watch ?? []).map(([who, from = 0, to = end - start]) => ({ who, from, to })), runsOut: more.runsOut ?? '', jolts: more.jolts ?? false, darkFrom: more.darkFrom ?? 99, faces: more.faces ?? 4 });
const card = (name, start, end) => ({ ...shot(name, start, end, '', cam([0, 0, 0], [0, 0, 1], 0)), set: 'Card' });

// The runners in the middle of both rooms, and the bottom of the cupboard.
const Runner = [ground([-1.08, -1, -8.4], [1.08, 0.022, 7.7])], LongRunner = [ground([-1.13, -1, -10.3], [1.13, 0.022, 10.3])], Cupboard = ground([-1.9, -1, 5], [-0.99, 0.085, 6.05]);
// What stands and hangs in the middle of the gallery: nobody can run there.
const Middle = ['Portrait gallery bench', 'Portrait gallery bench cloth', 'Portrait gallery flap'];
const Corridor = 'Arched corridor', Cold = [0.55, 0.68, 1], Warm = [1, 0.74, 0.5];
// How he breaks is a film of the part "turn", DemonTurn. From is its second where the shot begins, and no shot may go over one of its cuts (DemonTurn.Cuts). It has its own camera, its own light and its own dark place.
const breaking = (name, start, end, from) => shot(name, start, end, 'Portrait gallery', cam([0, 1.4, 3], [0, 1.4, 0], 40), { hides: [...Middle, 'Skylights'], lamps: [[0, 0]], cast: [go('Demon', [[0, 0, 0]], { reel: { from, speed: 1 } })], runsOut: 'he goes on breaking', jolts: name.includes('falls') });

// The gym bro and his chair are the thread: he talks in the cupboard, he is caught, he is freed, and he is the one who comes too late.
export const shots = [
    // ---- 0.0 He is polite, and he stands too still.
    shot('01 smile', 0, 2.5, 'Hall', cam([1.3, 1.75, 7.95], [5, 1.82, 8.1], 13.5, { fovEnd: 10.5, toEnd: [5, 1.86, 8.1] }), {
        cast: [go('Demon', [[0, 5, 8.1, 0, 270]], { danger: 0, look: 'camera' })], lights: [light([3.4, 2.5, 8.6], 1, 5, Warm)], watch: [['Demon']],
    }),
    card('02 black', 0, 0.5),
    // ---- 3.0 Four friends, and what they think it is.
    shot('03 stare', 0, 2.5, 'Hall', cam([-8.9, 1.85, 8.0], [5, 0.75, 8.05], 42, { fromEnd: [-8.5, 1.85, 8.0], toEnd: [5, 0.35, 8.05], fovEnd: 40 }), {
        faces: 1.5,
        cast: [go('Driver', [[0, -4.5, 6.2, 0, 90]], { look: 'Demon' }), go('Nerd', [[0, -4.5, 7.3, 0, 90]], { look: 'Demon' }), go('Tourist', [[0, -4.5, 8.7, 0, 90]], { look: 'Demon' }), go('Bro', [[0, -4.5, 9.8, 0, 90]], { look: 'Demon' }), go('Demon', [[0, 5, 8.1, 0, 270]], { danger: 0, look: 'camera' })],
        lights: [light([3.6, 2.9, 8.1], 3, 6, Warm), light([-6.4, 2.6, 8], 1.6, 5, Cold)], watch: [['Driver'], ['Nerd'], ['Tourist'], ['Bro'], ['Demon']],
    }),
    shot('04 seven', 0, 2, 'Hall', cam([0, 8.2, 16.4], [0, 8.3, 27], 46, { fovEnd: 43 }), {
        lamps: [[0, 0.6]], moves: [move('Minute hand', [0, 9.4, 25], [[0, [0, 0, 0], [0, 0, -6]], [0.4, [0, 0, 0], [0, 0, -6]], [0.52, [0, 0, 0], [0, 0, 0]]]), move('Hour hand', [0, 9.4, 25], [[0, [0, 0, 0], [0, 0, -150]]])], lights: [light([0, 8.4, 22], 7, 9, Warm)],
    }),
    shot('09 gerald', 0, 3, 'Bedroom', cam([-4.1, 1.62, 3.2], [-5.45, 1.42, 4.4], 42, { fovEnd: 37 }), {
        mime: 'Stare', lights: [light([-4.2, 2.2, 3.4], 2.5, 4, Warm)], watch: [['Gerald']], runsOut: 'he goes on looking at us',
    }),
    shot('05 parade', 0, 2, 'Library', cam([-2.4, 1.2, 4.0], [0.6, 0.95, 2.6], 44, { toEnd: [-0.1, 0.95, 2.6] }), {
        faces: 3,
        cast: [go('Tourist', [[0, 0.1, 2.6], [2, -1.0, 2.6]], { holds: 'Bust of the host' }), go('Bro', [[0, 1.75, 2.6], [2, 0.6, 2.6]], { holds: 'Golden chair', look: 'camera' })], lights: [light([0.3, 2.6, 4.2], 6, 7, Warm)], watch: [['Tourist'], ['Bro']], runsOut: 'they walk on',
    }),
    shot('06 clock', 0, 1.5, 'Dining hall', cam([4.6, 1.3, -1.6], [2.7, 1.05, 1.6], 46), {
        faces: 2,
        cast: [go('Nerd', [[0, 3.4, 2.2], [1.5, 3.4, 1.3]], { holds: 'Golden clock' })], lights: [light([3.6, 2.6, 0.4], 7, 8, Warm)], watch: [['Nerd']], runsOut: 'he walks on',
    }),
    shot('07 skeleton', 0, 2, Corridor, cam([0.3, 1.2, 2.3], [-0.02, 1.15, -4], 38, { fovEnd: 32, shake: 0.25 }), {
        lamps: [[0, 0.8]], grounds: Runner,
        cast: [go('Driver', [[0, 0.5, -1.5, 0, 0], [2, 0.5, -0.4, 0, 0]], { holds: 'Skeleton', look: [[0, 'camera'], [1.1, 'Nerd']] }),
            go('Nerd', [[0, -0.45, -1.6, 0, 0], [0.7, -0.45, -1.6, 0, 0], [2.0, -0.85, 3.9]], { look: [[0, 'camera'], [0.2, 'Demon'], [0.7, '']] }),
            go('Demon', [[0, -0.45, -4.6], [2, -0.45, -2.6]], { danger: 0, mood: 'Wanders', look: 'camera' })],
        lights: [light([0.2, 2.2, 1.6], 5, 6, Warm), light([-0.4, 2.3, -2.4], 3, 4, Warm)], watch: [['Driver'], ['Nerd', 0, 1.0], ['Demon', 1.4]], runsOut: 'the cut comes while he is still coming',
    }),
    // They know it before we do.
    shot('08 rats', 0, 1.5, Corridor, cam([0.15, 0.16, 2.6], [-0.05, 0.42, -4], 50, { shake: 0.15 }), {
        lamps: [[0, 0.8]], grounds: Runner,
        rats: [{ points: [[-0.5, 0.03, -1.6], [-0.35, 0.03, 0.6], [-0.55, 0.03, 4]], count: 4, from: -0.5, apart: 0.17 }, { points: [[0.6, 0.03, -1.3], [0.75, 0.03, 0.6], [0.6, 0.03, 4]], count: 4, from: -0.4, apart: 0.2 }, { points: [[0.1, 0.03, -2.0], [0.0, 0.03, -0.4], [0.25, 0.03, 1.6], [0.5, 0.03, 4]], count: 3, from: -0.2, apart: 0.24 }],
        cast: [go('Demon', [[0, 0.1, -4.6], [1.5, 0.1, -3.0]], { danger: 0, mood: 'Wanders', look: 'camera' })],
        lights: [light([0.2, 2.0, 0.6], 5, 6, Warm), light([-0.4, 2.3, -2.4], 3, 4, Warm)], runsOut: 'they run on',
    }),

    // ---- 17.5 Somebody eats what stands there. Nobody sees whose fingers they are.
    shot('10 eats', 0, 2, 'Drug room', cam([-1.05, 1.62, -2.75], [-0.35, 1.5, -0.6], 40, { fovEnd: 33, shake: 0.12 }), {
        faces: 3, cast: [go('Bro', [[0, -0.3, -0.7, 0, 200]], { eats: 1, look: [[0, ''], [1.35, 'camera']] }), go('Tourist', [[0, 0.75, -0.35, 0, 235]], { look: 'Bro' })],
        lights: [light([-1.3, 2.0, -1.9], 3, 4, Warm), light([0.9, 1.6, -1.2], 3, 4, [0.62, 1, 0.42])], watch: [['Bro'], ['Tourist']], runsOut: 'he goes on chewing',
    }),
    shot('10 wrong', 0, 1.5, 'Drug room', cam([-1.4, 1.5, -3.3], [0.25, 1.5, 0], 52, { fovEnd: 58, roll: 5, shake: 0.3 }), {
        faces: 3, dream: [{ Breath: 0.02, Melt: 0, Color: 0.05, Trails: 0.1, Split: 0.1, Swirl: 0.1 }, { Breath: 0.12, Melt: 0.12, Color: 0.5, Trails: 0.4, Split: 0.5, Swirl: 0.6 }],
        cast: [go('Bro', [[0, -0.3, -0.7, 0, 200]], { look: [[0, 'camera'], [0.45, 'far']] }), go('Tourist', [[0, 0.75, -0.5, 0, 225]], { look: [[0, 'Bro'], [0.8, 'up']] }), go('Nerd', [[0, 1.6, -0.6, 0, 230]], { look: 'Bro' })],
        lights: [light([-1.3, 2.0, -1.9], 3, 4, [1, 0.45, 0.85]), light([0.9, 1.6, -1.2], 4, 5, [0.62, 1, 0.42])], watch: [['Bro'], ['Tourist'], ['Nerd']], runsOut: 'the walls go on breathing',
    }),
    shot('19 roof', 0, 4, 'Drug room', cam([3.5, 1.05, -2.2], [-6, 3.2, -0.9], 62, { fromEnd: [3.0, 1.0, -2.1], toEnd: [-6, 3.75, -0.7], fovEnd: 53, shake: 0.5 }), {
        faces: 1.5, roof: [[-0.1, 4.6], [0, 4.66], [1.45, 5.58], [2.75, 8], [4, 9.2]], tilt: [[0, 0], [0.12, 2.4], [0.4, 1.8], [1.4, 3], [1.65, 11], [2.0, 22], [2.6, 26], [4, 31]], feels: 1.75, grabs: 2.75,
        cast: [go('Bro', [[0, -1.5, -1.5, 0, 90], [0.5, -1.5, -1.5, 0, 90], [1.0, -1.5, -1.5, 0, 265], [2.8, -1.5, -1.5, 0, 265], [3.6, -0.9, -1.7, 0, 270]], { look: [[0, 'camera'], [0.35, 'up']] }), go('Tourist', [[0, -1.9, -3.0, 0, 262]], { look: [[0, ''], [0.4, 'up']] }), go('Nerd', [[0, -2.4, -0.1, 0, 280]], { look: [[0, ''], [0.3, 'up']] })],
        lights: [light([1.0, 1.9, -2.8], 2.5, 5, [1, 0.5, 0.8])], runsOut: 'the fingers come on', jolts: true,
    }),
    card('19 gone', 0, 0.5),
    // ---- 25.5 He hears you.
    shot('11 hears', 0, 2, Corridor, cam([0.2, 1.45, 3.4], [0, 1.5, -3], 30, { fovEnd: 17, toEnd: [0, 1.68, -3] }), {
        lamps: [[0, 0.22]], grounds: Runner, cast: [go('Demon', [[0, 0, -2.4, 0, 180], [0.85, 0, -2.4, 0, 180], [1.2, 0, -2.4, 0, 352]], { danger: 0, look: [[0, 'far'], [0.36, ''], [0.7, 'camera']] })],
        lights: [light([0.9, 2.3, -1.2], 3, 4, Cold), light([-0.6, 2.2, -4.6], 3.5, 5, Warm)], watch: [['Demon']],
    }),
    shot('12 cupboard', 0, 4.5, Corridor, cam([-1.6, 1.5, 5.525], [1.4, 1.42, 5.53], 62, { toEnd: [1.4, 1.5, 5.53], shake: 0.06 }), {
        faces: 3, grounds: Runner,
        lamps: [[0, 0.8], [1.8, 0.8], [1.9, 0.42]], moves: [move('Leaf', [-1.12, 0.08, 5.95], [[4.25, [0, 0, 0], [0, 62, 0]], [4.5, [0, 0, 0], [0, -5, 0]]])],
        cast: [go('Bro', [[0, 0.3, 5.6, 0, 270]], { holds: 'Golden chair', look: [[0, 'camera'], [3.75, 'Demon']] }),
            go('Demon', [[0, 1.0, 0.9], [1.1, 0.9, 1.4], [2.7, 0.95, 4.6], [3.2, 1.2, 5.1], [3.5, 1.2, 5.1, 0, 285]], { danger: 0, mood: 'Wanders', look: 'Bro' })],
        lights: [light([-0.4, 2.3, 5.0], 2.4, 4, Warm, { off: 1.85 }), light([-0.6, 1.9, 5.4], 0.8, 3, Cold)], watch: [['Bro', 0.1, 4.2]], darkFrom: 4.3, runsOut: 'the leaf falls shut',
    }),
    card('12 shut', 0, 0.5),
    shot('13 dragged', 0, 1.5, Corridor, cam([0.35, 1.2, 8.3], [0.0, 0.95, 3.2], 34, { shake: 0.1 }), {
        lamps: [[0, 0.8]], lights: [light([1.2, 2.3, 6.2], 5, 7, Warm), light([0.4, 2.4, 2.4], 2.5, 6, Warm)], grounds: Runner, props: [prop('Golden chair', [-0.68, 0.33, 3.4], [0, 150, 90])],
        cast: [go('Demon', [[0, 0.66, 2.8], [1.5, 0.61, 0.85]], { danger: 0.6, mood: 'Drags' }), go('Bro', [[0, 0, 0]], { pose: 'Dragged', look: 'camera' })], watch: [['Bro'], ['Demon']], runsOut: 'he is dragged on',
    }),
    // Camera and lights are placed from the hook: the floor below it, z to the friend.
    shot('14 tied', 0, 1.5, 'Library', cam([-1.6, 1.3, 0.95], [0, 1.2, 0.35], 70, { fovEnd: 66 }), {
        faces: 2, worn: [[0, 2], [0.65, 2], [0.75, 3.1], [1.5, 3.4]],
        cast: [go('Bro', [[0, 0, 0]], { pose: 'Tied', look: [[0, 'camera'], [0.5, 'Nerd']] }), go('Nerd', [[0, 0, 0]], { frees: 'Bro' })],
        lights: [light([-0.8, 2.3, 1.6], 2, 5, Warm)], watch: [['Bro'], ['Nerd']], runsOut: 'he is not down yet',
    }),
    // ---- 29.5 Every hour.
    shot('15 hours', 0, 2.5, 'Hall', cam([0, 8.7, 17.4], [0, 8.3, 27], 46, { fovEnd: 42 }), {
        lamps: [[0, 0.6], [2, 0.6], [2.1, 0.35]], moves: [move('Minute hand', [0, 9.4, 25], [[0, [0, 0, 0], [0, 0, 0]], ...Array.from({ length: 24 }, (_, i) => [0.1 + (i + 1) * 1.9 / 24, [0, 0, 0], [0, 0, 75 * (i + 1)]])]), move('Hour hand', [0, 9.4, 25], [[0, [0, 0, 0], [0, 0, -150]], [2, [0, 0, 0], [0, 0, 0]]])],
        lights: [light([0, 8.4, 22], 7, 9, Warm, { off: 2 }), light([0, 8.4, 22], 7, 9, [1, 0.25, 0.14], { on: 2 })],
    }),
    // ---- 32.0 The change.
    breaking('16 still', 0, 1, 0.28), breaking('16 neck', 0, 1, 1.32), breaking('16 ribs', 0, 1, 2.4), breaking('16 snap', 0, 0.5, 3.47), breaking('17 falls', 0, 0.5, 6.25),
    // ---- 36.0 Run.
    shot('17 back', 0, 1, 'Portrait gallery', cam([0.95, 1.45, 1.6], [0.1, 0.8, -3], 56, { fromEnd: [0.95, 1.5, 4.8], toEnd: [0.1, 0.8, 1.1], isEven: true, shake: 0.9 }), {
        hides: Middle, grounds: LongRunner,
        lamps: [[0, 1]], cast: [go('Demon', [[0, 0.1, -2.9], [1, 0.1, 2.0]], { danger: 1, mood: 'Hunts', look: 'camera' })], lights: [light([0.6, 2.2, 0.2], 14, 7, [1, 0.36, 0.2]), light([0.5, 2.0, 3.6], 8, 5, [1, 0.4, 0.24])], watch: [['Demon']], runsOut: 'on the run',
    }),
    shot('18 run', 0, 1.5, 'Portrait gallery', cam([0.1, 1.05, 5.9], [0, 1.1, 0], 44, { fromEnd: [0.1, 1.05, 8.6], toEnd: [0, 1.1, 2.4], isEven: true, shake: 0.6 }), {
        hides: Middle, grounds: LongRunner,
        lamps: [[0, 1.4]], cast: [go('Nerd', [[0, -0.68, -1.7], [1.5, -0.68, 5.0]], { look: 'camera' }), go('Tourist', [[0, 0.8, -1.2], [1.5, 0.8, 5.3]], { look: [[0, 'camera'], [0.6, 'Demon'], [1.1, 'camera']] }), go('Demon', [[0, 0.05, -6.5], [1.5, 0.05, 3.3]], { danger: 1, mood: 'Hunts', look: 'camera' })],
        lights: [light([0.6, 2.2, 2.0], 9, 9, Warm, { hangsOn: 'Nerd' }), light([0.4, 2.2, 1.2], 9, 6, [1, 0.36, 0.2], { hangsOn: 'Demon' })], watch: [['Nerd'], ['Tourist']], runsOut: 'on the run',
    }),
    shot('18 bro', 0, 1, Corridor, cam([-0.35, 2.3, 2.6], [0.2, 1.2, -1], 52, { fromEnd: [-0.35, 2.3, 6.1], toEnd: [0.2, 1.2, 2.6], isEven: true, shake: 0.8 }), {
        faces: 3, lamps: [[0, 0.6]], grounds: Runner,
        cast: [go('Bro', [[0, 0.35, -0.6], [1, 0.35, 3.3]], { holds: 'Golden chair', look: 'camera' }), go('Demon', [[0, -0.2, -5.4], [1, -0.2, -0.4]], { danger: 1, mood: 'Hunts', look: 'Bro' })],
        lights: [light([0.6, 2.2, 1.6], 7, 7, Warm, { hangsOn: 'Bro' }), light([0.4, 2.2, 1.2], 9, 6, [1, 0.36, 0.2], { hangsOn: 'Demon' })], watch: [['Bro']], runsOut: 'on the run',
    }),
    // Over his back.
    shot('18 hunts', 0, 1, 'Portrait gallery', cam([-0.9, 2.2, 8.6], [-0.1, 0.9, 2.5], 54, { fromEnd: [-0.83, 2.0, 3.53], toEnd: [-0.03, 0.83, -2.9], isEven: true, shake: 1.1 }), {
        faces: 3, hides: Middle, grounds: LongRunner, lamps: [[0, 1.4]],
        cast: [go('Demon', [[0, 0.3, 5.6], [1, 0.3, 0.13]], { danger: 1, mood: 'Hunts', look: 'Driver' }), go('Driver', [[0, -0.5, 1.2], [1, -0.5, -3.2]], { holds: 'Skeleton' })],
        lights: [light([0.8, 2.4, -1.4], 9, 8, Warm, { hangsOn: 'Driver' }), light([0.6, 2.4, 0.4], 10, 6, [1, 0.36, 0.2], { hangsOn: 'Demon' })], runsOut: 'on the run',
    }),
    // ---- 42.0 Home. All but one.
    shot('20 door', 0, 2.5, 'Bedroom', cam([0.35, 1.6, -0.6], [0.4, 1.1, -5.5], 48, { fromEnd: [0.37, 1.6, -0.68], fovEnd: 47.5, shake: 0.2 }), {
        faces: 1.5, hides: ['Bricked door'],
        grounds: [ground([-0.88, -1, -5], [1.95, 0.045, -3.54])], joins: [join('Hall', 'Left', 'Hall')], doors: [door('Hall', 'Left', -2, 1.75, { takes: 0.25 }), door('Bedroom', 'Hall', -2, 1.75, { takes: 0.25 })],
        cast: [go('Driver', [[0, 1.52, -2.8, 0, 215]], { look: [[0, 'Bro'], [2.05, 'Nerd']] }), go('Nerd', [[0, -0.85, -3.2, 0, 150]], { look: [[0, 'Bro'], [2.1, 'Driver']] }), go('Tourist', [[0, 0.95, -2.3, 0, 205]], { look: [[0, 'Bro'], [2.15, 'camera']] }),
            go('Bro', [[0, 0.1, -10.4], [1.9, 0.1, -5.7]], { holds: 'Golden chair', look: 'camera' }), go('Demon', [[0, 1.5, -15], [1.9, 0.85, -6.6]], { danger: 1, mood: 'Hunts', look: 'Bro' })],
        lights: [light([0.5, 2.4, -2.2], 2, 5, Warm), light([0.2, 2.6, -8.5], 6, 7, [1, 0.45, 0.25], { off: 1.95 }), light([0.5, 2.3, 1.4], 9, 6, [1, 0.36, 0.2], { hangsOn: 'Demon', off: 1.95 })], watch: [['Driver'], ['Nerd'], ['Tourist'], ['Bro', 0, 1.7]],
    }),
    card('21 black', 0, 0.5),
    card('22 title', 0, 3.5),
    // ---- 50.5 Through the peephole of their own door.
    shot('23 guys', 0, 3, 'Bedroom', cam([0.45, 1.5, -5.75], [0.5, 1.42, -9], 58), {
        faces: 2, joins: [join('Hall', 'Left', 'Hall')], doors: [door('Hall', 'Left', -2), door('Bedroom', 'Hall', -2)],
        cast: [go('Bro', [[0, 0.5, -7.35, 0, 0]], { holds: 'Golden chair', look: 'camera' }), go('Demon', [[0, 1.35, -11.2], [0.9, 1.35, -11.2], [2.4, 1.02, -8.5], [2.6, 1.02, -8.5, 0, 350]], { danger: 1, mood: 'Wanders', look: 'camera' })],
        lights: [light([0.4, 2.3, -6.4], 2.5, 4, Warm), light([-0.3, 2.3, 1.3], 9, 5, [1, 0.4, 0.22], { hangsOn: 'Demon', on: 1.7 })], watch: [['Bro']], runsOut: 'it goes black before he is there',
    }),
    // ---- 56.0 Nothing, and then he is here.
    card('23 gone', 0, 1),
    breaking('24 scream', 0, 0.75, 7.32),
    card('24 end', 0, 0.75),
];

// Only what is said in the game; without a name it is a caption. Length is how long the words stand; they are gone before the cut.
const say = (shot, after, who, text, stays) => ({ shot, start: after, who, text, stays });
export const lines = [
    say('03 stare', 0.4, '', 'Four friends.', 1.8),
    say('04 seven', 0.1, '', 'One night.', 1.6),
    say('09 gerald', 0.3, 'Gerald', 'One night, I booked. One.', 2.4),
    say('05 parade', 0.1, '', 'Take everything.', 1.6),
    say('11 hears', 0, '', 'He hears you.', 1.75),
    say('12 cupboard', 0.5, 'Bro', 'Room for two?', 1.5),
    say('15 hours', 0, '', 'Every hour he gets worse.', 2),
    say('23 guys', 0.8, 'Bro', 'Guys?', 1.4),
];
export const cards = { '22 title': ['Co-op horror', '1 to 4 players'] };

// The noises and the music are made by score.sh, from the shots.
export const sounds = [];
// Every shot begins where the one before ends: only how long it is counts above.
for (const [i, s] of shots.entries()) { const long = s.end - s.start; s.start = shots[i - 1]?.end ?? 0; s.end = s.start + long; }
for (const l of lines) l.start += shots.find(s => s.name === l.shot).start;
export const duration = shots.at(-1).end;

// ---- What has to be true before anything is drawn ----
const say2 = text => { throw new Error(text); };
for (const s of shots) {
    const long = s.end - s.start, last = Math.max(0, ...[...s.cast.filter(a => !s.watch.length || s.watch.some(w => w.who === a.who && w.to >= long)).flatMap(a => a.marks), ...s.moves.flatMap(m => m.marks), ...s.basket].map(m => m.t));
    if (s.set !== 'Card' && !s.runsOut && last > long - 0.2) say2(`${s.name}: something still moves at ${last}, and it ends at ${long}.`);
    if (s.set !== 'Card' && long < 0.5 && !s.cast.some(a => a.reel.speed)) say2(`${s.name} is too short to see.`);
}
for (const l of lines) {
    const s = shots.find(s => l.start >= s.start && l.start < s.end);
    if (l.start + l.stays > s.end - 0.2) say2(`"${l.text}" is not gone before the cut.`);
    if (l.stays < 0.7 + l.text.split(' ').length * 0.25) say2(`"${l.text}" is too short to read.`);
}
for (const x of sounds) if (!fs.existsSync(path.join(root, 'Assets/Sounds', x.clip + '.wav'))) say2(`There is no sound ${x.clip}.`);
if (process.argv[1]?.endsWith('plan.mjs')) {
    fs.writeFileSync(path.join(here, 'plan.json'), JSON.stringify({ duration, shots, lines: lines.filter(l => l.who), cards: Object.entries(cards).map(([name, rows]) => ({ name, rows })), sounds }, null, 1));
    console.log(`${shots.length} shots, ${duration} seconds`);
}
