// Writes SHOTLIST.md from the plan, so that the two never differ: shotlist.mjs <out.md>
import fs from 'fs';
import { shots, lines, sounds, duration } from './plan.mjs';

const Picture = {
    '01': 'Two friends run at us through the arched corridor, tied wrist to wrist. The host stands still behind them, and then he runs too.',
    '02': 'CARD, written with a pen, then burnt from the middle: "Earlier that evening / everybody was still polite."',
    '03': 'The castle in full, the van goes up to it.', '04': 'The host in front of his doors, in the courtyard.', '05': 'The nerd, not at ease.',
    '06': 'CARD, invitation: "You are expected. / Bring luggage. Bring friends." Red stamp: "DO NOT BE LATE".',
    '07': 'The great hall in full. Four guests walk in and look up, the host waits at the stairs.', '08': 'Bedroom. The host holds out both hands for their wrists.',
    '09': 'Close on two wrists and the chain, up to two faces that look at each other. One step back, and it is tight.',
    '10': 'CARD, letters of brass fall down and the chain between them snaps tight: "TWO GUESTS. / ONE CHAIN."',
    '11': 'The host looks at us, runs away BACKWARDS and slams the door.', '12': 'The same door, the two open it: a library.', '13': 'Their faces.', '14': 'The same door again: now a bath house.',
    '15': 'CARD, the letters walk, the paper tears in two: "The house does the walking. / Do try to keep up."',
    '16': 'The library from the gallery, the two very small.', '17': 'Through the eyes of the nerd: the big one ahead on the chain, along the pool.', '18': 'One golden chair, and a hole in the floor before it.', '19': 'They run under the great pendulum.',
    '20': 'CARD, a sign on chains: "PLEASE DO NOT SEPARATE THE GUESTS". Stamp: "IT UPSETS THE HOUSE".',
    '21': 'Through the eyes of the nerd: running after the big one in a corridor that gets smaller.', '22': 'The gallery. The portraits look better than they do.', '23': 'The gym bro shows his arms to nobody in particular.', '24': 'Pip takes a photo of us. Flash.',
    '25': 'CARD, clock to twelve: "Dinner is at midnight. / You are the guests of honour."',
    '26': 'Running, from behind.', '27': 'The big red doors swing open by themselves.', '28': 'The long table. Everybody already looks at us.', '29': 'Far away in the dark: he stands still with a candle.', '30': 'The big one drags the nerd around the corner.', '31': 'The face of the great clock.', '32': 'The baths, low over the water.', '33': 'The chain snaps tight between them.', '34': 'Through the eyes of the nerd, backwards: he comes.', '35': 'He stands in the doorway. The door slams and the lamps die.',
    '36': 'STOP. The dark hall. The two stand still. After 2.6 s a candle lights up right behind them.', '37': 'He sprints out of the dark, into the lens.', '38': 'Black.',
    '39': 'The host at the head of the table, quite calm.', '40': 'The big one tastes.', '41': 'TITLE: the chain pulls tight, the letters fall, the castle lights up and grins: "ALL IN / You came together. You stay together."',
    '42': 'Through the eyes of the big one: a door opens a crack. He is behind it. It shuts.', '43': 'END CARD: logo, "ALL IN", "2 PLAYER CO-OP", stamp "COMING SOON", "Dinner is included."',
};
const Music = {
    '01': 'low pulse, riser', '02': 'cut to a music box', '03': 'holiday tune, sunny', '06': 'one wrong note, stamp', '07': 'organ and choir, grand', '08': 'heartbeat, the tune in minor', '09': 'hit when it is tied', '10': 'drums up, hit', '11': 'riser, slam', '12': 'DROP: strings in eighths, drums', '15': 'hit', '16': 'the tune joins, horns', '19': 'choir joins', '20': 'hit', '23': 'everything out but a tuba and plucks', '25': 'ticks, two bells, riser', '26': 'a hit on every cut from here, 8ths to 32nds, everything rises', '35': 'slam, everything stops', '36': 'NOTHING. One breath, one polite cough', '37': 'riser, scream of strings', '38': 'echo dies, then real silence', '39': 'music box, very soft', '41': 'full orchestra, hit at 75.0', '42': 'nothing', '43': 'organ, then the holiday tune without its last note',
};
const n = x => String(+x.toFixed(2)), p = v => `${n(v.x)}, ${n(v.y)}, ${n(v.z)}`, text = ['# All In: shot list', '', `${n(duration)} seconds, ${shots.length} shots, 120 beats a minute. Written by shotlist.mjs from plan.mjs, so change the plan and not this list.`, 'Camera: from, to (metres in the room, x right, y up, z forward) and the angle; an arrow is where it ends.', '', '| Time | Shot | Picture | Camera | Music and sound | Words |', '|---|---|---|---|---|---|'];
let staged = 0;
for (const s of shots) {
    const key = s.name.slice(0, 2), c = s.camera, moves = p(c.from) !== p(c.fromEnd) || p(c.to) !== p(c.toEnd) || c.fov !== c.fovEnd;
    if (!Picture[key]) throw new Error(`Nothing is written about ${s.name}.`);
    if (s.set !== 'Card') staged += Math.round((s.end - s.start) * 60);
    const camera = s.set === 'Card' ? 'card' : s.set === 'Arrival' ? `the opening film from ${n(s.filmAt)} s` : c.eyes ? `eyes of ${c.eyes}, ${c.fov}°` : `${p(c.from)} to ${p(c.to)}, ${c.fov}°${moves ? ` → ${p(c.fromEnd)} to ${p(c.toEnd)}, ${c.fovEnd}°` : ''}`;
    const heard = [...new Set(sounds.filter(x => x.at >= s.start && x.at < s.end).map(x => x.clip.replace(/ \d$/, '').toLowerCase()))].join(', ');
    const said = lines.filter(l => l.start >= s.start && l.start < s.end).map(l => `${n(l.start)} ${l.who}: "${l.text}"`).join('<br>');
    text.push(`| ${n(s.start)}-${n(s.end)} | ${s.name}${s.set === 'Card' ? '' : ` (${s.room || 'Arrival'})`} | ${Picture[key]} | ${camera} | ${[Music[key], heard].filter(Boolean).join('. ')} | ${said} |`);
}
text.push('', `Recorded in Unity: ${staged} frames. At the measured 7 frames a second (drawn at 3840x2160) that is about ${Math.ceil(staged / 7 / 60)} minutes, plus 0.7 s of running up before every shot and three times Play Mode.`, '');
fs.writeFileSync(process.argv[2], text.join('\n'));
