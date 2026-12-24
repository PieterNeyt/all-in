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
const go = (who, marks, more = {}) => ({ who, pose: more.pose ?? 'Stand', holds: more.holds ?? '', holdsFrom: more.holdsFrom ?? 0, grasp: Grasps[who + ' ' + more.holds] ?? grasp([0, 0, 0], [0, 0, 0], [0, 0, 0], 0, 0), reaches: more.reaches ?? '', rest: { at: v(more.rest?.at ?? [0, 0, 0]), turned: v(more.rest?.turned ?? [0, 0, 0]), takes: more.rest?.takes ?? 0 }, reel: more.reel ?? { from: 0, speed: 0 }, touches: (more.touches ?? []).map(v), reachesFrom: more.reachesFrom ?? 0, danger: more.danger ?? 0, mood: more.mood ?? 'Stares', crouch: more.crouch ?? 0,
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
// darkFrom: from when the picture may be black.
// watch: whose head has to be whole in the picture, from when until when. runsOut: the cut comes on purpose while something still moves.
const shot = (name, start, end, room, camera, more = {}) => ({ name, start, end, set: 'Night', room, camera, cast: more.cast ?? [], doors: more.doors ?? [], moves: more.moves ?? [], props: more.props ?? [], sparks: more.sparks ?? [], welds: more.welds ?? [], cords: (more.cords ?? []).map(c => ({ points: c.map(v) })), grounds: more.grounds ?? [], joins: more.joins ?? [], lights: more.lights ?? [], hides: more.hides ?? [], shows: more.shows ?? [],
    lamps: (more.lamps ?? [[0, 1]]).map(([t, level]) => ({ t, level })), basket: (more.basket ?? []).map(([t, height]) => ({ t, height })), watch: (more.watch ?? []).map(([who, from = 0, to = end - start]) => ({ who, from, to })), runsOut: more.runsOut ?? '', darkFrom: more.darkFrom ?? 99, faces: more.faces ?? 4 });
const card = (name, start, end) => ({ ...shot(name, start, end, '', cam([0, 0, 0], [0, 0, 1], 0)), set: 'Card' });

// The runners in the middle of both rooms, and the bottom of the cupboard.
const Runner = [ground([-1.08, -1, -8.4], [1.08, 0.022, 7.7])], LongRunner = [ground([-1.13, -1, -10.3], [1.13, 0.022, 10.3])], Cupboard = ground([-1.9, -1, 5], [-0.99, 0.085, 6.05]);
// What stands and hangs in the middle of the gallery: nobody can run there.
const Middle = ['Portrait gallery bench', 'Portrait gallery bench cloth', 'Portrait gallery flap'];
// Tight over the gym bro as he lies on the bed: per rope [across, high, along] from the middle of his chest on the mattress, his feet along +.
const Tied = [
    [[-0.42,-0.015,-0.211],[-0.403,0.087,-0.21],[-0.382,0.187,-0.209],[-0.302,0.243,-0.205],[-0.202,0.268,-0.2],[-0.101,0.287,-0.195],[0.002,0.293,-0.19],[0.105,0.298,-0.185],[0.204,0.276,-0.18],[0.302,0.245,-0.175],[0.383,0.187,-0.171],[0.403,0.086,-0.17],[0.421,-0.015,-0.169]],
    [[-0.479,-0.015,0.129],[-0.451,0.083,0.127],[-0.388,0.152,0.123],[-0.29,0.181,0.117],[-0.193,0.21,0.112],[-0.095,0.239,0.106],[0.004,0.255,0.1],[0.104,0.238,0.094],[0.202,0.211,0.088],[0.3,0.183,0.082],[0.398,0.155,0.076],[0.459,0.083,0.072],[0.484,-0.015,0.071]],
    [[-0.355,-0.015,0.475],[-0.332,0.053,0.477],[-0.287,0.102,0.48],[-0.221,0.13,0.485],[-0.155,0.159,0.489],[-0.085,0.169,0.494],[-0.013,0.169,0.499],[0.059,0.169,0.504],[0.13,0.168,0.509],[0.194,0.135,0.514],[0.257,0.1,0.518],[0.305,0.052,0.521],[0.331,-0.015,0.523]],
    [[-0.205,-0.015,0.89],[-0.191,0.033,0.89],[-0.177,0.082,0.889],[-0.149,0.118,0.887],[-0.099,0.119,0.885],[-0.049,0.12,0.882],[0.001,0.12,0.88],[0.052,0.121,0.877],[0.102,0.122,0.875],[0.152,0.122,0.872],[0.177,0.082,0.871],[0.19,0.034,0.87],[0.203,-0.015,0.87]],
].map(rope => rope.map(([x, y, z]) => [0.92 - x, y < 0 ? 0.82 : 0.9 + y, 3.45 - z])).flatMap((rope, i) => i < 2 ? [rope, rope.map(([x, y, z]) => [x, y, z - 0.026])] : [rope]);
const Corridor = 'Arched corridor', Cold = [0.55, 0.68, 1], Warm = [1, 0.74, 0.5];
// How he breaks is a film of the part "turn", DemonTurn. From is its second where the shot begins, and no shot may go over one of its cuts (DemonTurn.Cuts). It has its own camera, its own light and its own dark place.
const breaking = (name, start, end, from) => shot(name, start, end, 'Portrait gallery', cam([0, 1.4, 3], [0, 1.4, 0], 40), { hides: [...Middle, 'Skylights'], lamps: [[0, 0]], cast: [go('Demon', [[0, 0, 0]], { reel: { from, speed: 1 } })], runsOut: 'he goes on breaking' });

// Until twelve he is the host, white and in uniform; the change is the climax. His scream comes only after the shut door.
export const shots = [
    // ---- One runs, and behind him stands somebody who was not there.
    shot('01 skeleton', 0, 2.5, Corridor, cam([0.3, 1.2, 2.3], [-0.02, 1.15, -4], 38, { fovEnd: 32, shake: 0.25 }), {
        lamps: [[0, 0.8]], grounds: Runner,
        cast: [go('Driver', [[0, 0.5, -1.5, 0, 0], [2.5, 0.5, -0.4, 0, 0]], { holds: 'Skeleton', look: [[0, 'camera'], [1.5, 'Nerd']] }),
            go('Nerd', [[0, -0.45, -1.6, 0, 0], [0.7, -0.45, -1.6, 0, 0], [2.0, -0.85, 3.9]], { look: [[0, 'camera'], [0.2, 'Demon'], [0.7, '']] }),
            go('Demon', [[0, -0.45, -4.6], [2.5, -0.45, -2.6]], { danger: 0, mood: 'Wanders', look: 'camera' })],
        lights: [light([0.2, 2.2, 1.6], 5, 6, Warm), light([-0.4, 2.3, -2.4], 3, 4, Warm)], watch: [['Driver'], ['Nerd', 0, 1.1], ['Demon', 1.7]], runsOut: 'the hook stops hard while he is still coming',
    }),
    // ---- Four backs, and the host.
    shot('03 stare', 0, 1.5, 'Hall', cam([-8.9, 1.85, 8.0], [5, 1.2, 8.05], 42, { fromEnd: [-8.6, 1.82, 8.0], fovEnd: 38 }), {
        faces: 1.5,
        cast: [go('Driver', [[0, -4.5, 6.2, 0, 90]], { look: 'Demon' }), go('Nerd', [[0, -4.5, 7.3, 0, 90]], { look: 'Demon' }), go('Tourist', [[0, -4.5, 8.7, 0, 90]], { look: 'Demon' }), go('Bro', [[0, -4.5, 9.8, 0, 90]], { look: 'Demon' }), go('Demon', [[0, 5, 8.1, 0, 270]], { danger: 0, look: 'camera' })],
        lights: [light([3.6, 2.9, 8.1], 3, 6, Warm), light([-6.4, 2.6, 8], 1.6, 5, Cold)], watch: [['Driver'], ['Nerd'], ['Tourist'], ['Bro'], ['Demon']],
    }),
    shot('04 smile', 0, 1.5, 'Hall', cam([1.3, 1.75, 7.95], [5, 1.82, 8.1], 12.5, { fovEnd: 11 }), {
        cast: [go('Demon', [[0, 5, 8.1, 0, 270]], { danger: 0, look: 'camera' })], lights: [light([3.4, 2.5, 8.6], 1, 5, Warm)], watch: [['Demon']],
    }),
    // ---- They think that it is a job.
    card('05 loot', 0, 1.5),
    shot('07 parade', 0, 1.5, 'Library', cam([-2.4, 1.2, 4.0], [0.6, 0.95, 2.6], 44, { toEnd: [0.05, 0.95, 2.6] }), {
        faces: 3,
        cast: [go('Tourist', [[0, 0.1, 2.6], [1.5, -0.75, 2.6]], { holds: 'Bust of the host' }), go('Bro', [[0, 1.75, 2.6], [1.5, 0.9, 2.6]], { holds: 'Golden chair', look: 'camera' })], lights: [light([0.3, 2.6, 4.2], 6, 7, Warm)], watch: [['Tourist'], ['Bro']], runsOut: 'they walk on',
    }),
    // A door that is welded shut, and somebody who keeps watch.
    shot('06 weld', 0, 2, 'Library', cam([1.75, 1.45, -7.2], [-0.8, 1.2, -7.35], 42, { fromEnd: [1.55, 1.45, -7.2], shake: 0.1 }), {
        faces: 2, welds: ['Hall'], lamps: [[0, 0.7]],
        cast: [go('Nerd', [[0, -0.8, -7.6, 0, 180]], { holds: 'Welder' }), go('Tourist', [[0, -1.0, -6.55, 0, 60]], { look: [[0, 'far'], [1.2, 'camera']] })],
        sparks: [spray([-0.8, 1.2, -8.2], [0, 0.2, 1], 2.4, 0.5, 40, { atEnd: [-0.8, 1.35, -8.2] })],
        lights: [light([-0.75, 1.3, -8.0], 3, 4, [0.75, 0.86, 1]), light([0.6, 2.4, -6.4], 2.5, 5, Warm)], watch: [['Nerd'], ['Tourist']], runsOut: 'the sparks fly on',
    }),
    shot('06 clock', 0, 1.5, 'Dining hall', cam([4.6, 1.3, -1.6], [2.7, 1.05, 1.6], 46), {
        faces: 2,
        cast: [go('Nerd', [[0, 3.4, 2.2], [1.5, 3.4, 1.3]], { holds: 'Golden clock' })], lights: [light([3.6, 2.6, 0.4], 7, 8, Warm)], watch: [['Nerd']], runsOut: 'he walks on',
    }),
    shot('08 gerald', 0, 2.5, 'Bedroom', cam([-3.6, 1.7, 2.78], [-5.57, 1.5, 3.56], 55, { fromEnd: [-3.7, 1.7, 2.84] }), {
        basket: [[0.1, 0], [1.1, 1]], props: [prop('Skeleton', [0, 0.02, 0], [0, 0, 0], { hangsOn: 'Gerald basket', big: 0.49 })],
        lights: [light([-4.2, 2.2, 3.4], 3, 4, Warm)], watch: [['Gerald']],
    }),
    // ---- Hold your breath.
    shot('11 cupboard', 0, 4.5, Corridor, cam([-1.6, 1.5, 5.525], [1.4, 1.42, 5.53], 62, { toEnd: [1.4, 1.5, 5.53], shake: 0.06 }), {
        faces: 3, grounds: Runner,
        lamps: [[0, 0.8], [1.8, 0.8], [1.9, 0.3]], moves: [move('Leaf', [-1.12, 0.08, 5.95], [[3.75, [0, 0, 0], [0, 62, 0]], [4.25, [0, 0, 0]]])],
        cast: [go('Bro', [[0, 0.3, 5.6, 0, 270]], { holds: 'Golden chair', look: [[0, 'camera'], [3.1, 'Demon']] }),
            go('Demon', [[0, 1.0, 0.9], [1.1, 0.9, 1.4], [2.7, 0.95, 4.6], [3.1, 1.2, 5.1], [3.3, 1.2, 5.1, 0, 285]], { danger: 0, mood: 'Wanders', look: 'Bro' })],
        lights: [light([-0.4, 2.3, 5.0], 2.4, 4, Warm, { off: 1.85 }), light([-0.6, 1.9, 5.4], 0.35, 3, Cold)], watch: [['Bro', 0.1, 3.5]], darkFrom: 4,
    }),
    shot('12 dragged', 0, 1.5, Corridor, cam([0.35, 1.2, 8.3], [0.0, 0.95, 3.2], 34, { shake: 0.1 }), {
        lamps: [[0, 0.8]], lights: [light([1.2, 2.3, 6.2], 5, 7, Warm), light([0.4, 2.4, 2.4], 2.5, 6, Warm)], grounds: Runner, props: [prop('Golden chair', [-0.68, 0.33, 3.4], [0, 150, 90])],
        cast: [go('Demon', [[0, 0.66, 2.8], [1.5, 0.61, 0.85]], { danger: 0, mood: 'Drags' }), go('Bro', [[0, 0, 0]], { pose: 'Dragged', look: 'camera' })], watch: [['Bro'], ['Demon']], runsOut: 'he is dragged on',
    }),
    shot('15 tied', 0, 2, 'Bedroom', cam([-0.55, 1.95, 1.75], [1.15, 1.2, 3.4], 42, { fromEnd: [-0.45, 1.9, 1.85] }), {
        faces: 2, cords: Tied,
        cast: [go('Bro', [[0, 0.92, 3.9, 0.9, 180]], { pose: 'Bed', look: [[0, 'camera'], [0.7, 'Nerd']] }), go('Nerd', [[0, 1.62, 2.95, 0, 285]], { reaches: 'Night ropes 3', touches: [[0.02, 0.32, 0.2], [-0.12, 0.31, 0.06]], look: 'Bro' })],
        lights: [light([0.2, 2.3, 2.4], 2, 5, Warm)], watch: [['Bro'], ['Nerd']],
    }),
    // ---- It goes wrong.
    card('09 twelve', 0, 2),
    shot('10 strike', 0, 1, 'Hall', cam([0, 8.7, 17.4], [0, 9.4, 27], 36, { fovEnd: 33 }), {
        lamps: [[0, 0.6]], moves: [move('Minute hand', [0, 9.4, 25], [[0, [0, 0, 0], [0, 0, -354]], [0.3, [0, 0, 0], [0, 0, -354]], [0.42, [0, 0, 0], [0, 0, -360]]])], lights: [light([0, 8.4, 22], 7, 9, Warm)],
    }),
    // ---- The change.
    breaking('16 still', 0, 1, 0.28), breaking('16 neck', 0, 1, 1.32), breaking('16 ribs', 0, 1, 2.4), breaking('16 snap', 0, 0.5, 3.47), breaking('17 jaw', 0, 1, 5.1), breaking('17 falls', 0, 0.5, 6.25),
    // ---- Run.
    shot('17 back', 0, 1, 'Portrait gallery', cam([0.95, 1.45, 1.6], [0.1, 0.8, -3], 56, { fromEnd: [0.95, 1.5, 4.8], toEnd: [0.1, 0.8, 1.1], isEven: true, shake: 0.9 }), {
        hides: Middle, grounds: LongRunner,
        lamps: [[0, 0.5]], cast: [go('Demon', [[0, 0.1, -2.9], [1, 0.1, 2.0]], { danger: 1, mood: 'Hunts', look: 'camera' })], lights: [light([0.6, 2.2, 0.2], 14, 7, [1, 0.36, 0.2]), light([0.5, 2.0, 3.6], 8, 5, [1, 0.4, 0.24])], watch: [['Demon']], runsOut: 'on the run',
    }),
    shot('18 run', 0, 1.5, 'Portrait gallery', cam([0.1, 1.05, 5.9], [0, 1.1, 0], 44, { fromEnd: [0.1, 1.05, 8.6], toEnd: [0, 1.1, 2.4], isEven: true, shake: 0.6 }), {
        hides: Middle, grounds: LongRunner,
        lamps: [[0, 0.9]], cast: [go('Nerd', [[0, -0.68, -1.7], [1.5, -0.68, 5.0]], { look: 'camera' }), go('Tourist', [[0, 0.8, -1.2], [1.5, 0.8, 5.3]], { look: [[0, 'camera'], [0.6, 'Demon'], [1.1, 'camera']] }), go('Demon', [[0, 0.05, -6.5], [1.5, 0.05, 2.4]], { danger: 1, mood: 'Hunts', look: 'camera' })],
        lights: [light([0.6, 2.2, 2.0], 9, 9, Warm, { hangsOn: 'Nerd' }), light([0.4, 2.2, 1.2], 9, 6, [1, 0.36, 0.2], { hangsOn: 'Demon' })], watch: [['Nerd'], ['Tourist']], runsOut: 'on the run',
    }),
    shot('19 door', 0, 3, 'Bedroom', cam([0.55, 1.4, 1.5], [0.35, 0.92, -5.5], 43, { fromEnd: [0.5, 1.4, 1.3], shake: 0.2 }), {
        faces: 1.5,
        grounds: [ground([-0.88, -1, -5], [1.95, 0.045, -3.54])], joins: [join('Hall', 'Left', 'Hall')], doors: [door('Hall', 'Left', -2, 1.7, { takes: 0.3 }), door('Bedroom', 'Hall', -2, 1.7, { takes: 0.3 })],
        cast: [go('Driver', [[0, 0.5, -5.4], [1.5, 0.35, -1.85], [1.8, 0.35, -1.6, 0, 0]], { holds: 'Skeleton', look: 'camera' }), go('Nerd', [[0, -1.0, -3.1, 0, 150], [0.95, -1.0, -3.1, 0, 150], [1.5, -0.95, -2.75, 0, 120]], { look: [[0, 'Demon'], [1.75, 'Driver']] }), go('Tourist', [[0, 1.75, -1.35, 0, 215], [0.95, 1.75, -1.35, 0, 215], [1.4, 1.85, -1.0, 0, 215]], { look: [[0, 'Demon'], [1.75, 'Driver']] }),
            go('Demon', [[0, 1.6, -16], [1.6, 0.95, -7.55]], { danger: 1, mood: 'Hunts', look: 'Driver' })],
        lights: [light([0.5, 2.4, -2.2], 2, 5, Warm), light([0.2, 2.6, -8.5], 5, 7, [1, 0.45, 0.25], { off: 1.9 })], watch: [['Driver', 0.2], ['Nerd'], ['Tourist']],
    }),
    card('20 black', 0, 0.75),
    breaking('20 scream', 0, 0.75, 7.32),
    card('21 title', 0, 3.5),
    // ---- One more: he does not see what burns behind him.
    shot('22 dynamite', 0, 3, 'Hall', cam([1.12, 1.42, 1.02], [-1.2, 1.3, 0.8], 48), {
        faces: 2, lamps: [[0, 0.6]], shows: ['Great door bundle'],
        cast: [go('Bro', [[0, -1.55, 1.45, 0, 185], [0.3, -1.55, 1.45, 0, 185], [0.75, -1.55, 1.45, 0, 88]], { holds: 'Golden chair', look: [[0, ''], [0.6, 'camera'], [2.2, 'up']] })],
        sparks: [spray([0.34, 1.23, 0.47], [0.5, 0.6, 0.6], 0.9, 0.3, 16)],
        lights: [light([0.45, 1.35, 0.8], 2.5, 2.5, [1, 0.6, 0.25]), light([-0.3, 2.3, 2.6], 3, 5, Warm), light([0, 1.6, 0.9], 40, 26, [1, 0.74, 0.42], { on: 2.9 })], watch: [['Bro', 0.75]], runsOut: 'the fuse burns, and the cut is the bang',
    }),
    card('23 end', 0, 1),
];

// Only what is said in the game. Length is how long the words stand; they are gone before the cut.
const say = (shot, after, who, text, stays) => ({ shot, start: after, who, text, stays });
export const lines = [
    say('08 gerald', 0.2, 'Gerald', 'I know whose this was.', 2),
    say('11 cupboard', 0.5, 'Bro', 'Room for two?', 1.5),
    say('22 dynamite', 0.9, 'Bro', 'Guys?', 1.5),
];
export const cards = { '05 loot': ['Loot everything.'], '09 twelve': ['Back by', 'midnight.'], '21 title': ['Co-op horror', '1 to 4 players'] };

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
    if (s.set !== 'Card' && long < 1 && !s.cast.some(a => a.reel.speed)) say2(`${s.name} is too short to see.`);
}
for (const l of lines) {
    const s = shots.find(s => l.start >= s.start && l.start < s.end);
    if (l.start + l.stays > s.end - 0.2) say2(`"${l.text}" is not gone before the cut.`);
    if (l.stays < 0.7 + l.text.split(' ').length * 0.25) say2(`"${l.text}" is too short to read.`);
}
for (const x of sounds) if (!fs.existsSync(path.join(root, 'Assets/Sounds', x.clip + '.wav'))) say2(`There is no sound ${x.clip}.`);
if (process.argv[1]?.endsWith('plan.mjs')) {
    fs.writeFileSync(path.join(here, 'plan.json'), JSON.stringify({ duration, shots, lines, cards: Object.entries(cards).map(([name, rows]) => ({ name, rows })), sounds }, null, 1));
    console.log(`${shots.length} shots, ${duration} seconds`);
}
