// node measure.mjs <folder with wavs> [name...]: peak, loudest tenth of a second, sharpness (part of the energy above 4 kHz), click at start, end and seam.
import fs from 'fs'; import path from 'path';
const [dir, ...only] = process.argv.slice(2);
for (const f of fs.readdirSync(dir).filter(f => f.endsWith('.wav') && (!only.length || only.some(o => f.startsWith(o))))) {
    const b = fs.readFileSync(path.join(dir, f)), n = (b.length - 44) / 4 | 0; let peak = 0, sum = 0, high = 0, best = 0, win = 0, lp = 0, step = 0, before = 0; const a = 1 - Math.exp(-2 * Math.PI * 4000 / 48000), W = 4800, sq = new Float32Array(n);
    for (let i = 0; i < n; i++) { const l = b.readInt16LE(44 + i * 4) / 32000, r = b.readInt16LE(46 + i * 4) / 32000, m = (l + r) / 2; peak = Math.max(peak, Math.abs(l), Math.abs(r)); sq[i] = (l * l + r * r) / 2; sum += sq[i]; lp += (m - lp) * a; high += (m - lp) ** 2; win += sq[i] - (i >= W ? sq[i - W] : 0); best = Math.max(best, win / W); before = m; }
    const at = i => b.readInt16LE(44 + i * 4) / 32000;
    console.log(f.slice(0, -4).padEnd(22), (n / 48000).toFixed(1).padStart(5) + ' s', 'peak', peak.toFixed(2), 'average', Math.sqrt(sum / n).toFixed(3), 'loudest', Math.sqrt(best).toFixed(3), 'sharp', (high / sum).toFixed(3), 'seam', Math.abs(at(0) - at(n - 1)).toFixed(3));
}
