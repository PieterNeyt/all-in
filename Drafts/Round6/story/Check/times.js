// Calculates how long every chapter takes, from lines.json and the ways in StorySetup. A player who keeps up, a second for every turn of the friends.
const lines = JSON.parse(require('fs').readFileSync(process.argv[2], 'utf8')).lines, speed = 1.3;
let t = 0, start = 0, quiet = 0;
const say = (group, gap) => { for (const l of lines.filter(l => l.id.slice(0, l.id.lastIndexOf('.')) === group)) quiet = Math.max(quiet, t) + gap + l.text.length / (l.speaker === 'Host' ? 15 : 19.5) + 0.45; };
const hush = () => t = Math.max(t, quiet), wait = s => t += s, end = name => { console.log(`${name.padEnd(12)} ${(t - start).toFixed(0).padStart(4)} s   until ${t.toFixed(0)}`); start = t; };
const cross = m => m / 2.9 + 0.6;
const early = process.argv[3] === 'early';
if (early) { wait(27); } else {
    say('hall', .8); hush(); wait(1); say('sofa', .5); const a = t; hush(); t = Math.max(t, a + cross(8)); say('lift', .7); hush(); wait(1);
    const b = t; say('cases', .6); hush(); t = Math.max(t, b + cross(14.5)); say('bell', .7); hush(); wait(.5); say('squats', .9); hush(); t = Math.max(t, 45);
}
wait(1.2); end('Arrival');
wait(1.5); say('welcome', .2); hush(); wait(.5); say('rules', .6); hush(); end('Welcome');
let from = t; say('stairs', .7); wait(12.9 / speed + .8); console.log('  walk', (t - from).toFixed(1), 'talk', (quiet - from).toFixed(1)); hush(); say('clock', .4); hush(); end('Upstairs');
from = t; say('corridor', .8); wait(32.6 / speed + 1); console.log('  walk', (t - from).toFixed(1), 'talk', (quiet - from).toFixed(1)); hush(); from = t; say('friends', .3); wait(6); hush(); wait(1.2); end('FriendsRoom');
from = t; say('banging', .4); say('yours', .5); wait(11.2 / speed + .8); console.log('  walk', (t - from).toFixed(1), 'talk', (quiet - from).toFixed(1)); hush(); from = t;
say('bed', 0); say('room', .8); hush(); wait(1); say('chair', .6); hush(); wait(1); say('look', .8); hush(); wait(5); console.log('  in the room', (t - from).toFixed(1)); end('Bedroom');
say('ready', 0); hush(); wait(.8 + 1.6); console.log('  tied at', t.toFixed(0)); say('tie', 0); hush(); wait(.5); say('tight', .3); say('dinner', .5); hush(); wait(1 + 26 / 9 + 2); end('Tied');
