// Reading time of every line, and speaking time per part, before and after: node Check/times.mjs <copy>
import fs from 'fs';
const root = new URL('../../../../', import.meta.url), copy = process.argv[2];
const files = ['lines', 'Parts/castle', 'Parts/rooms2', 'Parts/dinner', 'Parts/below', 'Parts/cellar', 'Parts/escape', 'Parts/home'];
const read = (base, f) => JSON.parse(fs.readFileSync(new URL(`Assets/Resources/${f}.json`, base), 'utf8')).lines;
const slow = l => ['Host', 'Guest', 'Gerald'].includes(l.speaker), voice = (l, t, a, b) => t.length / (slow(l) ? a : b) + 0.15;
const before = (l, t) => voice(l, t, 15, 19.5) + 0.3, shown = (l, t) => Math.max(1.8, t.length / 13 + 0.5), ways = l => [l.text, ...(l.variants ?? [])];
const texts = new Set(), ids = new Set();
let most = 0;
for (const f of files) {
    const old = read(root, f), now = read(new URL('file:///' + copy.replace(/\\/g, '/').replace(/\/?$/, '/')), f), had = new Set(old.map(l => l.id));
    const sum = (all, how) => all.reduce((s, l) => s + how(l, l.text), 0), turns = now.filter((l, i) => i && now[i - 1].id.replace(/\.\d+$/, '') === l.id.replace(/\.\d+$/, '') && now[i - 1].speaker !== l.speaker).length;
    const variants = now.reduce((n, l) => n + ways(l).length, 0) - old.reduce((n, l) => n + ways(l).length, 0) - (now.length - old.length);
    console.log(`${f.padEnd(13)} lines ${old.length} -> ${now.length}, new variants ${variants}, spoken once each ${sum(old, before).toFixed(0)} s -> ${(sum(now, shown) + turns * 0.25).toFixed(0)} s, of which only slower reading ${(sum(old, shown) - sum(old, before)).toFixed(0)} s`);
    for (const l of now) {
        if (ids.has(l.id)) throw new Error('twice ' + l.id);
        ids.add(l.id);
        for (const t of ways(l)) {
            if (voice(l, t, 14, 16) > shown(l, t)) throw new Error('voice longer than words ' + l.id);
            if (!had.has(l.id) && texts.has(t)) throw new Error('said before ' + t);
            texts.add(t);
            most = Math.max(most, shown(l, t));
        }
    }
}
console.log(`longest line ${most.toFixed(1)} s; no id twice, no new line that was said before, no voice longer than its words`);
