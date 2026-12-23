// The trailer on paper: the only place where times, places, words and sounds stand. node plan.mjs writes plan.json, which the stage, the sound, the cards and trailer.sh read.
// Beat is half a second, a bar is two. Places are metres in the room itself, seen as Unity does: x right, y up, z forward. Times inside a shot start at 0.
import fs from 'fs';
import path from 'path';

const v = ([x, y, z]) => ({ x, y, z });
// From and to of the camera, and where it is at the end.
const cam = (from, to, fov, more = {}) => ({ from: v(from), to: v(to), fromEnd: v(more.fromEnd ?? from), toEnd: v(more.toEnd ?? to), fov, fovEnd: more.fovEnd ?? fov, shake: more.shake ?? 0, roll: more.roll ?? 0, eyes: more.eyes ?? '', isEven: more.isEven ?? false });
// [time, x, z, y, turn]: without a turn somebody looks where they go.
const go = (who, marks, more = {}) => ({ who, act: more.act ?? '', actFrom: more.actFrom ?? 0, look: more.look ?? '', crouch: more.crouch ?? 0, seat: more.seat ?? '', marks: marks.map(([t, x, z, y = 0, turn = 999]) => ({ t, x, y, z, turn })) });
const door = (room, name, opens, shuts = 99, more = {}) => ({ room, name, opens, shuts, takes: more.takes ?? 0.45, wide: more.wide ?? 84 });
const shot = (name, start, end, set, room, camera, more = {}) => ({ name, start, end, set, room, camera, cast: more.cast ?? [], doors: more.doors ?? [], joins: more.joins ?? [], lights: more.lights ?? [], isTied: more.isTied ?? false, lamps: more.lamps ?? 1, lampsEnd: more.lampsEnd ?? more.lamps ?? 1, filmAt: more.filmAt ?? 0 });
const film = (name, start, end, filmAt, camera) => shot(name, start, end, 'Arrival', '', camera ?? cam([0, 0, 0], [0, 0, 1], 0), { filmAt });
const card = (name, start, end) => shot(name, start, end, 'Card', '', cam([0, 0, 0], [0, 0, 1], 0));
const light = (at, power, range, color = [1, 0.62, 0.32], more = {}) => ({ at: v(at), power, range, color: v(color), on: more.on ?? 0, off: more.off ?? 99, hangsOn: more.hangsOn ?? '' });
const join = (room, port, to) => ({ room, port, to });

export const shots = [
    // ---- The hook: no explanation, two people, one chain, one problem.
    shot('01 run', 0, 2.5, 'Castle', 'Arched corridor', cam([0.25, 1.05, 5.4], [0, 1.25, -3], 44, { fromEnd: [0.1, 1.0, 7.2], toEnd: [0, 1.4, 0], shake: 0.35 }), {
        isTied: true, lamps: 0.85,
        cast: [go('Nerd', [[0, -0.5, -4.6], [2.5, -0.5, 4.5]], { look: 'camera' }), go('Driver', [[0, 0.5, -5.3], [2.5, 0.55, 3.8]], { look: 'camera' }), go('Host', [[0, 0, -9.0], [0.5, 0, -9.0], [2.5, 0, 1.2]], { act: 'HostRun', look: 'camera' })],
        lights: [light([0, 1.9, 1.4], 4, 7, [1, 0.62, 0.32], { hangsOn: 'Host' }), light([0.3, 2.1, 7.0], 6, 8, [1, 0.74, 0.5])],
    }),
    card('02 earlier', 2.5, 5),
    // ---- Arrival, false friendliness.
    film('03 castle', 5, 8, 28.2),
    film('04 welcome', 8, 11.5, 43.05),
    film('05 never told', 11.5, 13.5, 46.65),
    card('06 expected', 13.5, 16),
    shot('07 hall', 16, 19, 'Castle', 'Hall', cam([-7.8, 6.7, 0.9], [1.2, 1.2, 12], 58, { fromEnd: [-4.8, 7.2, 0.9], toEnd: [0.6, 2.2, 13] }), {
        cast: [go('Host', [[0, 0, 10.6, 0, 180]], { act: 'Offer', look: 'Driver' }), go('Nerd', [[0, -0.7, 4.6], [3, -0.6, 8.8]], { look: 'up' }), go('Driver', [[0, 0.7, 4.1], [3, 0.6, 8.3]], { look: 'up' }), go('Tourist', [[0, -1.7, 4.2], [3, -1.7, 7.7]], { look: 'up' }), go('Bro', [[0, 1.7, 3.8], [3, 1.7, 7.4]], { look: 'Host' })],
    }),
    // ---- The turn.
    shot('08 wrists', 19, 21.5, 'Castle', 'Bedroom', cam([2.6, 1.5, -3.4], [0.2, 1.25, -0.3], 36, { fromEnd: [2.35, 1.45, -3.1] }), {
        cast: [go('Host', [[0, 0.9, 0.4, 0, 236]], { act: 'Offer', look: 'Driver' }), go('Nerd', [[0, -0.7, 0.0, 0, 76]], { look: 'Host' }), go('Driver', [[0, -0.7, -1.1, 0, 47]], { look: 'Host' })],
        lights: [light([1.0, 2.2, -1.9], 4, 7, [1, 0.74, 0.5])],
    }),
    shot('09 tied', 21.5, 25, 'Castle', 'Bedroom', cam([0.1, 0.95, -0.3], [0.2, 0.78, -1.6], 30, { fromEnd: [0.15, 1.4, 1.2], toEnd: [0.18, 1.3, -1.6], fovEnd: 42 }), {
        isTied: true, cast: [go('Nerd', [[0, -0.35, -1.6, 0, 15], [0.5, -0.35, -1.6, 0, 15], [0.8, -0.5, -1.65, 0, 15]], { look: 'Driver' }), go('Driver', [[0, 0.7, -1.6, 0, 345], [0.5, 0.7, -1.6, 0, 345], [0.8, 0.8, -1.65, 0, 345]], { look: 'Nerd' }), go('Host', [[0, 0.15, -3.0, 0, 0]], { look: 'camera' })],
        lights: [light([0.2, 2.2, 0.4], 4, 7, [1, 0.74, 0.5])],
    }),
    card('10 one chain', 25, 27.5),
    shot('11 host leaves', 27.5, 30, 'Castle', 'Entrance corridor', cam([0, 1.5, -4.3], [0, 1.45, 4], 52, { fromEnd: [0, 1.5, -3.9], shake: 0.12 }), {
        lamps: 0.7, cast: [go('Host', [[0, 0, -2.3, 0, 180], [0.5, 0, -2.3, 0, 180], [1.4, 0, 4.4, 0, 180], [2.05, 0, 9.4, 0, 180], [2.5, 0, 9.4, 0, 180]], { act: 'HostBack', look: 'camera' })],
        doors: [door('Entrance corridor', 'Next', 0.95, 1.95, { takes: 0.16, wide: -84 }), door('Library', 'Hall', 0.95, 1.95, { takes: 0.16 })], joins: [join('Library', 'Hall', 'Next')],
    }),
    // ---- The build.
    shot('12 door library', 30, 32, 'Castle', 'Entrance corridor', cam([0.3, 1.55, 0.5], [0, 1.5, 6], 50, { fromEnd: [0.2, 1.55, 1.5] }), {
        isTied: true, cast: [go('Nerd', [[0, -0.55, 3.0], [0.7, -0.55, 3.4], [2, -0.5, 6.2]]), go('Driver', [[0, 0.55, 2.6], [0.7, 0.5, 3.0], [2, 0.5, 5.6]])],
        doors: [door('Entrance corridor', 'Next', 0.1, 99, { wide: -84 }), door('Library', 'Hall', 0.1)], joins: [join('Library', 'Hall', 'Next')],
    }),
    shot('13 they look', 32, 33, 'Castle', 'Library', cam([0.2, 1.35, -3.6], [0, 1.45, -7], 38, { fromEnd: [0.15, 1.35, -4.0] }), {
        isTied: true, cast: [go('Nerd', [[0, 0.5, -7.0, 0, 350], [1, 0.45, -6.5, 0, 355]], { look: 'up' }), go('Driver', [[0, -0.6, -7.1, 0, 10], [1, -0.5, -6.6, 0, 5]], { look: 'Nerd' })],
        lights: [light([0.3, 2.2, -4.3], 6, 8, [1, 0.78, 0.55])],
    }),
    shot('14 door baths', 33, 34.5, 'Castle', 'Entrance corridor', cam([0.2, 1.55, 1.5], [0, 1.5, 6], 50, { fromEnd: [0.1, 1.55, 2.6] }), {
        isTied: true, cast: [go('Nerd', [[0, -0.55, 3.6], [0.5, -0.55, 3.7], [1.5, -0.55, 4.1]], { look: 'ahead' }), go('Driver', [[0, 0.55, 3.4], [1.5, 0.55, 3.8]], { look: 'Nerd' })],
        doors: [door('Entrance corridor', 'Next', 0.05, 99, { takes: 0.3, wide: -84 }), door('BathHouse', 'Previous', 0.05, 99, { takes: 0.3 })], joins: [join('BathHouse', 'Previous', 'Next')],
    }),
    card('15 walking', 34.5, 36),
    shot('16 library', 36, 38, 'Castle', 'Library', cam([5.6, 7.0, 4.2], [-2, 1.0, -3.2], 44, { fromEnd: [5.0, 7.3, 4.6], toEnd: [-1.2, 1.2, -2.8] }), {
        isTied: true, cast: [go('Nerd', [[0, -1.6, -4.6], [2, 0.6, -3.2]], { look: 'up' }), go('Driver', [[0, -2.8, -4.4], [2, -0.6, -3.6]], { look: 'Nerd' })],
        lights: [light([0, 5, 0], 22, 16, [1, 0.8, 0.58])],
    }),
    shot('17 eyes baths', 38, 39.5, 'Castle', 'BathHouse', cam([0, 0, 0], [1.6, 0.7, -3.4], 66, { eyes: 'Nerd', toEnd: [1.9, 0.9, -3.4] }), {
        isTied: true, cast: [go('Nerd', [[0, -2.2, -4.3], [1.5, -0.2, -4.25]]), go('Driver', [[0, -0.8, -4.5], [1.5, 1.25, -4.4]], { look: 'Nerd' })],
    }),
    shot('18 chairs', 39.5, 41, 'Castle', 'Chair room', cam([3.6, 1.9, 3.4], [-0.4, 0.9, -3.6], 46, { fromEnd: [3.0, 1.7, 2.8] }), {
        isTied: true, cast: [go('Nerd', [[0, -0.9, -4.4, 0, 30], [1.5, -0.7, -3.9, 0, 30]], { look: 'up' }), go('Driver', [[0, 0.3, -4.6, 0, 0], [1.5, 0.4, -4.2, 0, 0]], { look: 'Nerd' })],
    }),
    shot('19 clocks', 41, 42.5, 'Castle', 'Clock room', cam([0.6, 0.7, -6.0], [0, 3.4, 3], 62, { fromEnd: [-0.6, 0.6, -5.8] }), {
        isTied: true, cast: [go('Nerd', [[0, 2.2, -2.6], [1.5, -3.0, -2.9]]), go('Driver', [[0, 3.4, -2.7], [1.5, -1.8, -2.9]], { look: 'Nerd' })],
        lights: [light([0, 2.4, -5.2], 7, 9, [1, 0.74, 0.5])],
    }),
    card('20 separate', 42.5, 44),
    shot('21 eyes corridor', 44, 45.5, 'Castle', 'Shrinking corridor', cam([0, 0, 0], [0, 1.0, 8], 68, { eyes: 'Nerd' }), {
        isTied: true, cast: [go('Nerd', [[0, -0.2, -5.2], [1.5, -0.2, -0.6]], { crouch: 0.15 }), go('Driver', [[0, 0.15, -3.8], [1.5, 0.15, 0.7]])],
    }),
    shot('22 gallery', 45.5, 47, 'Castle', 'Portrait gallery', cam([1.5, 1.3, -1.2], [-1.6, 1.7, -4.4], 46, { fromEnd: [1.5, 1.35, -0.4], toEnd: [-1.6, 1.7, -3.6] }), {
        isTied: true, cast: [go('Nerd', [[0, -0.7, -5.2], [1.5, -0.7, -3.0]], { look: 'wall' }), go('Driver', [[0, 0.5, -5.6], [1.5, 0.5, -3.4]], { look: 'camera' })],
    }),
    shot('23 bro', 47, 49.5, 'Castle', 'Hall', cam([-3.9, 0.95, 7.6], [-6.0, 1.25, 5.2], 38, { fromEnd: [-4.2, 0.9, 7.3] }), {
        cast: [go('Bro', [[0, -6.0, 5.2, 0, 45]], { act: 'Flex', look: 'camera' }), go('Tourist', [[0, -7.0, 5.7, 0, 60]], { look: 'Bro' })],
    }),
    shot('24 pip', 49.5, 51, 'Castle', 'Hall', cam([7.3, 1.5, 6.6], [5.9, 1.05, 8.4], 42, { fromEnd: [7.1, 1.45, 6.9] }), {
        cast: [go('Tourist', [[0, 5.9, 8.4, 0, 140]], { act: 'Photo', actFrom: 0.7, look: 'camera' }), go('Bro', [[0, 4.95, 8.3, 0, 130]], { act: 'Hips', look: 'camera' })],
        lights: [light([6.2, 1.2, 8.0], 60, 9, [0.86, 0.93, 1], { on: 0.8, off: 0.92 })],
    }),
    card('25 midnight', 51, 53),
    shot('26 from behind', 53, 54, 'Castle', 'Portrait gallery', cam([0, 1.35, 1.6], [0, 1.2, 9], 60, { fromEnd: [0, 1.35, 5.4], toEnd: [0, 1.2, 12], shake: 0.3, isEven: true }), {
        isTied: true, lamps: 0.7, cast: [go('Nerd', [[0, -0.6, 3.6], [1, -0.55, 7.9]]), go('Driver', [[0, 0.55, 3.2], [1, 0.55, 7.5]])],
    }),
    shot('27 red doors', 54, 55, 'Castle', 'Hall', cam([5.6, 1.1, 8.0], [13, 1.7, 8.0], 50, { fromEnd: [7.6, 1.1, 8.0], isEven: true }), {
        doors: [door('Hall', 'Side door R', 0.25, 99, { takes: 0.4 }), door('Dining hall', 'Hall', 0.1, 99, { takes: 0.4 })], joins: [join('Dining hall', 'Hall', 'Right')],
    }),
    shot('28 table', 55, 56, 'Dinner', 'Dining hall', cam([0.8, 2.7, -8.4], [0, 1.5, 11.2], 30, { fromEnd: [0.75, 2.45, -2.6], isEven: true }), {
        cast: [go('Host', [[0, 0, 11.2, 0, 180]], { act: 'Sit', seat: 'Dining hall host chair', look: 'camera' }), go('Bro', [[0, 0, 0]], { act: 'Sit', seat: 'Seat 12', look: 'camera' }), go('Tourist', [[0, 0, 0]], { act: 'Sit', seat: 'Seat 11', look: 'camera' })],
    }),
    shot('29 candle', 56, 56.75, 'Castle', 'Arched corridor', cam([0.4, 1.5, -5.0], [0, 1.4, 8], 26, { fromEnd: [0.3, 1.5, -4.6] }), {
        lamps: 0.12, cast: [go('Host', [[0, 0, 7.6, 0, 180]], { act: 'HostStand', look: 'camera' })], lights: [light([0.1, 1.45, 0.45], 5, 6, [1, 0.62, 0.32], { hangsOn: 'Host' })],
    }),
    shot('30 dragged', 56.75, 57.5, 'Castle', 'Bent corridor', cam([-2.6, 0.7, -0.6], [-4.3, 0.85, -4.2], 58, { fromEnd: [-3.2, 0.75, 0.6], toEnd: [-3.8, 0.95, -2.2], roll: 7, shake: 0.3 }), {
        isTied: true, cast: [go('Driver', [[0, -4.2, -4.2], [0.75, -3.7, -1.1]]), go('Nerd', [[0, -4.8, -5.4], [0.75, -4.55, -2.3]], { look: 'camera' })],
    }),
    shot('31 clock face', 57.5, 58, 'Castle', 'Hall', cam([0, 9.4, 22.6], [0, 9.5, 27], 44, { fromEnd: [0, 9.4, 23.6], isEven: true })),
    shot('32 water', 58, 58.5, 'Castle', 'BathHouse', cam([5.6, 0.5, 3.6], [-3, 0.8, -2], 60, { fromEnd: [5.2, 0.5, 3.2], isEven: true }), {
        isTied: true, cast: [go('Nerd', [[0, -2.0, -3.9], [0.5, 0.1, -3.9]]), go('Driver', [[0, -3.3, -3.9], [0.5, -1.2, -3.9]])],
    }),
    shot('33 hands', 58.5, 59, 'Castle', 'Clock room', cam([-0.7, 1.2, -5.3], [-2.15, 1.2, -3.0], 44, { fromEnd: [-0.8, 1.2, -5.1], shake: 0.4 }), {
        isTied: true, cast: [go('Nerd', [[0, -2.7, -3.2, 0, 135], [0.5, -2.85, -3.2, 0, 135]], { look: 'Driver' }), go('Driver', [[0, -1.6, -2.8, 0, 200], [0.5, -1.35, -2.75, 0, 200]], { look: 'Nerd' })],
        lights: [light([-1.4, 2.1, -4.9], 4, 7, [1, 0.74, 0.5])],
    }),
    shot('34 eyes back', 59, 59.5, 'Castle', 'Portrait gallery', cam([0, 0, 0], [0, 1.5, -11], 62, { eyes: 'Nerd', shake: 0.5 }), {
        lamps: 0.35, cast: [go('Nerd', [[0, 0.8, 6.0, 0, 180], [0.5, 0.8, 7.6, 0, 180]]), go('Host', [[0, -0.8, -3.5], [0.5, -0.6, 1.0]], { act: 'HostRun', look: 'camera' })],
        lights: [light([0, 1.9, 1.4], 4, 7, [1, 0.62, 0.32], { hangsOn: 'Host' })],
    }),
    shot('35 slam', 59.5, 60, 'Castle', 'Bedroom', cam([2.9, 1.4, -1.0], [5.4, 1.5, -0.5], 50, { shake: 0.6 }), { cast: [go('Host', [[0, 6.3, -0.55, 0, 270]], { look: 'camera' })], lights: [light([0, 1.8, 1.0], 2.2, 4, [1, 0.62, 0.32], { hangsOn: 'Host' })], doors: [door('Bedroom', 'Next', -1, 0.12, { takes: 0.13 })], lampsEnd: 0 }),
    // ---- Nothing.
    shot('36 silence', 60, 64.5, 'Castle', 'Hall', cam([0.15, 1.45, 3.3], [0, 1.4, 6.4], 40, { fromEnd: [0.1, 1.5, 4.0] }), {
        isTied: true, lamps: 0.1, cast: [go('Nerd', [[0, -0.55, 6.4, 0, 172]], { look: 'left' }), go('Driver', [[0, 0.55, 6.5, 0, 190]], { look: 'Nerd' }), go('Host', [[0, 0.02, 9.2, 0, 180]], { act: 'HostStand', actFrom: 2.6, look: 'camera' })],
        lights: [light([0, 1.0, 5.0], 3.4, 5), light([0.1, 1.4, 8.8], 1.6, 3, [1, 0.62, 0.32], { on: 2.6 })],
    }),
    // ---- The scare: out of the dark, into the glass.
    shot('37 he comes', 64.5, 66, 'Castle', 'Arched corridor', cam([0, 1.55, 7.6], [0, 1.5, -6], 52, { shake: 0.25 }), {
        lamps: 0.22, cast: [go('Host', [[0, 0, -3.5], [1.05, 0, 6.35], [1.5, 0, 6.6]], { act: 'HostRun', actFrom: 1.05, look: 'camera' })],
        lights: [light([0, 1.9, 1.4], 4.5, 7, [1, 0.62, 0.32], { hangsOn: 'Host' })],
    }),
    card('38 black', 66, 67.5),
    // ---- The dry part.
    shot('39 sauce', 67.5, 71, 'Dinner', 'Dining hall', cam([0.55, 1.55, 7.9], [0, 1.45, 11.2], 34, { fromEnd: [0.4, 1.5, 8.3] }), {
        cast: [go('Host', [[0, 0, 0]], { act: 'Sit', seat: 'Dining hall host chair', look: 'camera' })],
        lights: [light([0.4, 2.0, 9.3], 4, 6, [1, 0.78, 0.55])],
    }),
    shot('40 salt', 71, 73, 'Dinner', 'Dining hall', cam([0.45, 1.5, 0.5], [-1.55, 1.25, -0.1], 36, { fromEnd: [0.35, 1.48, 0.45] }), {
        cast: [go('Driver', [[0, 0, 0]], { act: 'Sit', seat: 'Seat 7', look: 'camera' })],
    }),
    card('41 title', 73, 79.5),
    // ---- One more, after the title.
    shot('42 occupied', 79.5, 82.5, 'Castle', 'Entrance corridor', cam([0, 0, 0], [0.75, 1.62, 6.2], 58, { eyes: 'Driver', toEnd: [0.95, 1.68, 6.4] }), {
        cast: [go('Driver', [[0, 0.6, 3.2, 0, 0], [0.8, 0.6, 3.75, 0, 0], [3, 0.6, 3.75, 0, 0]]), go('Host', [[0, 1.0, 7.15, 0, 185]], { look: 'camera' })],
        doors: [door('Entrance corridor', 'Next', 0.8, 2.35, { takes: 0.5, wide: -36 }), door('Portrait gallery', 'Previous', -1, 99, { takes: 0.1 })], joins: [join('Portrait gallery', 'Previous', 'Next')],
        lights: [light([0, 1.7, 0.6], 2.5, 3, [1, 0.72, 0.42], { hangsOn: 'Host' })],
    }),
    card('43 end', 82.5, 90),
];

// Who says what, in the game's own voices and subtitles. Clip: in Assets/Resources/Voices; without one it is babbled now, by the same Babble.
export const lines = [
    { start: 8.25, who: 'Host', text: 'Welcome, welcome! You are exactly on time.', clip: '' },
    { start: 11.65, who: 'Nerd', text: 'We never told you a time.', clip: '' },
    { start: 19.5, who: 'Host', text: 'Wrists, please.', clip: 'tie.1 0' },
    { start: 21.9, who: 'Host', text: 'There. Now you can only get lost together.', clip: 'tight.1 0' },
    { start: 47.15, who: 'Bro', text: 'Does the library have my biography?', clip: '' },
    { start: 49.6, who: 'Tourist', text: 'Yes! It is very thin.', clip: '' },
    { start: 61.1, who: 'Driver', text: 'I think he is gone.', clip: '' },
    { start: 67.7, who: 'Host', text: 'There you are. I was worried about the sauce.', clip: 'dinner.late.1 0' },
    { start: 71.35, who: 'Driver', text: 'It needs salt.', clip: 'dinner.salt.1 0' },
    { start: 80.75, who: 'Host', text: 'Occupied.', clip: 'castle.occupied.1 0' },
    { start: 86.6, who: 'Host', text: 'Do bring a friend.', clip: '' },
];

// Things that are heard once: seconds, a file of Assets/Sounds, how loud, from which side.
export const sounds = [
    ...[0.1, 0.42, 0.75, 1.08, 1.4, 1.72, 2.04].flatMap((t, i) => [[t, `Step stone ${i % 4 + 1}`, 0.7, -0.3], [t + 0.16, `Step stone ${(i + 2) % 4 + 1}`, 0.7, 0.3]]),
    ...[0.2, 0.7, 1.25, 1.8].map((t, i) => [t, `Chain clink ${i % 4 + 1}`, 0.6, 0]), [0.45, 'He comes', 0.55, 0],
    ...[2.95, 3.3, 3.7, 4.05].map((t, i) => [t, `Pen scratches ${i % 4 + 1}`, 0.2, 0.1]),
    [5.6, 'Crow', 0.25, -0.6], ...[13.8, 14.15, 14.5].map((t, i) => [t, `Pen scratches ${i % 4 + 1}`, 0.2, 0]), [15.25, 'Slab sinks 1', 0.7, 0],
    [16.0, 'Hall door', 0.35, 0], [21.95, 'Chain tied', 0.9, 0], [22.35, 'Chain tightens 2', 0.6, 0],
    ...[25.25, 25.5, 25.75, 26.0, 26.25, 26.5].map((t, i) => [t, `Chain clink ${i % 4 + 1}`, 0.75, (i - 2.5) * 0.2]), [26.6, 'Chain tightens 1', 0.8, 0],
    [28.05, 'He runs', 0.5, 0], [28.45, 'Door flies open', 0.6, 0], [29.6, 'Hall door slams', 0.9, 0],
    [30.1, 'Creak 1', 0.4, 0], [33.0, 'Creak 2', 0.4, 0], [34.6, 'Castle moves', 0.6, 0], [38, 'Water rises', 0.18, 0.2],
    [42.6, 'Paper rustles 2', 0.7, 0], [43.3, 'Slab sinks 2', 0.8, 0], [50.3, 'Camera flash', 0.7, 0],
    [51.05, 'Clock gears', 0.5, 0], [52.5, 'Clock strike', 0.6, 0], [54.25, 'Door flies open', 0.55, 0.3], [56.8, 'Chain tightens 3', 0.9, 0], [57.0, 'Body dragged', 0.5, 0],
    [57.5, 'Clock strike', 0.6, 0], [58.5, 'Chain tightens 4', 0.9, 0], [59.0, 'He comes', 0.35, 0], [59.62, 'Hall door slams', 1, 0],
    [60.6, 'Breath scared', 0.22, -0.2], [63.0, 'Polite cough', 0.9, 0], [64.5, 'He comes', 0.9, 0], [65.55, 'He has you', 1, 0],
    ...[64.5, 64.67, 64.84, 65.01, 65.18, 65.35].map((t, i) => [t, `Host hammers ${i % 4 + 1}`, 0.8, 0]),
    [67.6, 'Dinner murmur', 0.25, 0], [67.75, 'Dome lifted', 0.3, 0.2], [71.05, 'Cutlery 2', 0.5, -0.1], [72.55, 'Plate 1', 0.3, 0.1],
    ...[73.6, 73.85, 74.1, 74.35, 74.6].map((t, i) => [t, `Chain clink ${i % 4 + 1}`, 0.6, (i - 2) * 0.25]), [79.7, 'Hall air', 0.3, 0],
    [80.3, 'Creak 3', 0.7, 0], [80.6, 'Door chain', 0.7, 0], [81.9, 'Door shuts', 0.9, 0], ...[83.4, 83.7].map((t, i) => [t, `Pen scratches ${i + 1}`, 0.2, 0]), [85.1, 'Slab sinks 3', 0.8, 0],
].map(([at, clip, loud, side]) => ({ at: +at.toFixed(3), clip, loud, side }));

export const duration = 90;

const wrong = [];
shots.forEach((s, i) => {
    if (s.start !== (i ? shots[i - 1].end : 0)) wrong.push(`${s.name} does not follow on the one before it`);
    if (Math.abs(s.start * 60 - Math.round(s.start * 60)) > 1e-6) wrong.push(`${s.name} does not begin on a frame`);
});
if (shots.at(-1).end !== duration) wrong.push('the last shot does not end at the end');
// Two who are tied together are never further apart than the chain is long.
const at = (marks, t) => { const n = marks.findIndex(m => m.t > t), i = n < 0 ? marks.length - 1 : Math.min(Math.max(n, 1), marks.length - 1), a = marks[Math.max(0, i - 1)], b = marks[i], k = b.t > a.t ? Math.min(1, (t - a.t) / (b.t - a.t)) : 0; return [a.x + (b.x - a.x) * k, a.z + (b.z - a.z) * k]; };
for (const s of shots.filter(s => s.isTied)) for (let t = 0; t <= s.end - s.start; t += 0.1) {
    const [a, b] = ['Nerd', 'Driver'].map(who => at(s.cast.find(c => c.who === who).marks, t)), far = Math.hypot(a[0] - b[0], a[1] - b[1]);
    if (far > 1.6 || far < 0.75) { wrong.push(`${s.name}: ${far.toFixed(2)} m between the two at ${t.toFixed(1)}`); break; }
}
if (wrong.length) throw new Error(wrong.join('\n'));

if (process.argv[1] && path.basename(process.argv[1]) === 'plan.mjs') {
    fs.writeFileSync(new URL('plan.json', import.meta.url), JSON.stringify({ duration, shots, lines, sounds }, null, 1));
    console.log(`${shots.length} shots, ${shots.filter(s => s.set === 'Card').length} of them cards, ${duration} s`);
}
