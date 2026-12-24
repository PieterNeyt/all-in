// The same lamps with the shadows of CheapShadows as this folder makes them. Rooms behind a shut door are not drawn, so they are left out.
import { load } from './tree.mjs'; import { level, drawn, tell, throws, box } from './count.mjs';
const none = ['Painting', 'Banner', 'Rug', 'Floor', 'Ceiling', 'Threshold', 'Place'], people = ['Player', 'Partner', 'Host', 'Guests', 'Friends', 'Own body', 'Company'];
const real = l => l.cast === 3 && l.path.endsWith('/Shadow') ? l.path.split('/').at(-2) : l.name;
export const isPerson = l => /\/Hips|\/Head|Own body|The Host|The gym bro|The tiny tourist|The IT nerd|The big one/.test(l.path);
export const keeps = l => { const long = 2 * Math.max(...l.info.e.map((e, i) => e * Math.abs(l.s[i]))); return !none.includes(real(l)) && !/Cobweb|Dinner dust/.test(l.path) && long >= (isPerson(l) ? 0.1 : 0.3); };
const k = n => (n / 1000).toFixed(0) + 'k';
const isMain = process.argv[1].endsWith('after.mjs');
const now = l => level(l, l.force >= 0 ? l.force : 0), then = l => keeps(l) ? level(l, 9) : 0;
if (isMain) for (const [scene, own] of [['Hall', 'Hall'], ['Dinner', 'Dining hall']]) {
    const s = load(`Scenes/${scene}.unity`), rooms = ['Hall', 'Dining hall', 'Entrance corridor', 'Arched corridor', 'Bedroom', 'Bedroom of the friends'].filter(r => r !== own);
    const looks = s.looks.filter(l => !rooms.includes(l.path.split('/')[0]) && l.active), lamps = s.lamps.filter(l => l.active && l.type !== 1 && l.path.startsWith(own + '/')), dark = lamps.filter(l => l.shadow);
    console.log(scene, 'roots', [...new Set(looks.map(l => l.path.split('/')[0]))].join(', '), 'lamps of its own', lamps.length);
    tell(scene + ' now', looks, dark, now); tell(scene + ' after', looks.filter(keeps), dark, then);
}
if (isMain) { const c = load('Scenes/Castle.unity'), roots = [...new Set(c.lamps.filter(l => l.shadow && l.type !== 1).map(l => l.path.split('/')[0]))];
for (const r of roots) { const looks = c.looks.filter(l => l.path.startsWith(r + '/') && l.on), dark = c.lamps.filter(l => l.shadow && l.path.startsWith(r + '/')); console.log(r); for (const d of dark) { const a = drawn(d, looks, now), b = drawn(d, looks.filter(keeps), then); console.log('  ', d.name.padEnd(22), d.type ? 'point' : 'spot', d.range, d.p.map(v => v.toFixed(1)).join(' '), k(a.triangles), a.draws, '->', k(b.triangles), b.draws); } } }
