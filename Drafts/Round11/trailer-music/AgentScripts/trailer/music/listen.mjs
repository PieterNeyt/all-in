// Nobody hears it here, so it is measured: loudness, hits against the table, tone balance, the hushes and the end.
import fs from 'fs';
import os from 'os';
import { execFileSync, spawnSync } from 'child_process';
const [table, folder] = process.argv.slice(2), F = process.env.F, Rate = 48000;
const rows = fs.readFileSync(table, 'utf8').split('\n').map(l => l.split('#')[0].trim().split(/\s+/)).filter(w => w[0]);
const of = kind => rows.filter(r => r[0] === kind);
const length = +of('length')[0][1];
const parts = of('part').map(r => ({ kind: r[1], start: +r[2], end: +r[3], beats: +r[4] }));
const hits = of('hit').map(r => ({ at: +r[1], kind: r[2] })), hushes = of('hush').map(r => ({ start: +r[1], end: +r[2] }));
const stills = of('still').map(r => ({ start: +r[1], end: +r[2] }));
const read = f => { const b = execFileSync(F, ['-loglevel', 'error', '-i', f, '-ac', '2', '-ar', '48000', '-f', 'f32le', '-'], { maxBuffer: 1 << 28 }); return new Float32Array(b.buffer.slice(b.byteOffset, b.byteOffset + b.length)); };
const dB = x => 10 * Math.log10(x + 1e-12);
const curve = f => {
    const text = spawnSync(F, ['-hide_banner', '-nostats', '-i', f, '-af', 'ebur128', '-f', 'null', '-'], { encoding: 'utf8', maxBuffer: 1 << 28 }).stderr;
    return [...text.matchAll(/t:\s*([\d.]+)\s+TARGET:.*?M:\s*(\S+)\s+S:/g)].map(m => ({ t: +m[1], M: Math.max(-70, +m[2] || -70) }));
};
const music = read(folder + '/music.wav'), M = curve(folder + '/music.wav');
const power = (s, a, b) => { let x = 0, n = 0; for (let i = Math.max(0, Math.round(a * Rate)); i < Math.min(s.length / 2, Math.round(b * Rate)); i++, n++) x += s[2 * i] ** 2 + s[2 * i + 1] ** 2; return dB(x / 2 / Math.max(1, n)); };
let wrong = 0;
const must = (ok, text) => { if (!ok) wrong++; console.log((ok ? '  ok    ' : '  WRONG ') + text); };

console.log('Loudness (400 ms, LUFS): middle and highest');
const mid = (c, a, b) => { const x = c.filter(p => p.t >= a + 0.4 && p.t <= b).map(p => p.M).sort((p, q) => p - q); return x.length ? x[x.length >> 1].toFixed(1) + ' / ' + x[x.length - 1].toFixed(1) : '-'; };
for (const p of parts) console.log(`  ${p.kind.padEnd(8)} ${p.start}-${p.end}  ${mid(M, p.start, p.end)}`);
const top = M.reduce((a, b) => b.M > a.M ? b : a);
must(stills.some(h => top.t > h.end && top.t < h.end + 1.2), `the loudest moment, ${top.M} at ${top.t.toFixed(2)} s, comes right after a silence`);
must(Math.round(music.length / 2) === length * Rate, `${music.length / 2 / Rate} s long`);

// A hit begins where the sound jumps furthest above what was there just before.
console.log('Hits');
const line = Array.from({ length: Math.floor(length * 1000) }, (_, i) => power(music, i / 1000, i / 1000 + 0.004));
const onset = at => {
    let best = [-99, 0];
    for (let i = Math.max(0, Math.round(at * 1000) - 60); i < at * 1000 + 60; i++) {
        const before = i < 4 ? -90 : Math.max(-90, ...line.slice(Math.max(0, i - 25), i - 3)), jump = line[i] - before;
        if (jump > best[0]) best = [jump, i / 1000 + 0.002];
    }
    return best;
};
for (const h of [...hits, ...parts.map(p => ({ at: p.start, kind: 'start of ' + p.kind }))].sort((a, b) => a.at - b.at)) {
    const [jump, at] = onset(h.at), off = (at - h.at) * 1000;
    if (h.kind.startsWith('start') && jump < 5) console.log(`  --    ${h.at} ${h.kind}: comes in softly`);
    else must(Math.abs(off) <= 17, `${h.at} ${h.kind}: ${off.toFixed(0)} ms, jump ${jump.toFixed(0)} dB`);
}

console.log('Silences');
for (const h of stills) { const x = Math.max(...line.slice(Math.round(h.start * 1000), Math.round(h.end * 1000) - 5)); must(x < -60, `${h.start}-${h.end}: at most ${x.toFixed(0)} dB`); }
// Cut off is a fall that no string and no room can make.
const cuts = [];
for (let t = 0.05; t < length - 0.05; t += 0.005) { const a = power(music, t - 0.03, t), b = power(music, t + 0.002, t + 0.032); if (a > -45 && a - b > 26) cuts.push(t.toFixed(2)); }
must(!cuts.length, `falls of more than 26 dB in 30 ms: ${cuts.length ? cuts.join(' ') : 'none'}`);

console.log('Tones, dB below the whole: low <120, thick 200-450, middle 450-2000, sharp 2500-5000, air >8000');
const bands = [[20, 120], [200, 450], [450, 2000], [2500, 5000], [8000, 20000]], N = 8192;
const fft = (re, im) => {
    const n = re.length;
    for (let i = 1, j = 0; i < n; i++) { let bit = n >> 1; for (; j & bit; bit >>= 1) j ^= bit; j ^= bit; if (i < j) [re[i], re[j]] = [re[j], re[i]]; }
    for (let len = 2; len <= n; len <<= 1) for (let k = 0; k < len / 2; k++) {
        const c = Math.cos(-2 * Math.PI * k / len), s = Math.sin(-2 * Math.PI * k / len);
        for (let i = 0; i < n; i += len) {
            const a = i + k, b = a + len / 2, x = re[b] * c - im[b] * s, y = re[b] * s + im[b] * c;
            re[b] = re[a] - x; im[b] = im[a] - y; re[a] += x; im[a] += y;
        }
    }
};
for (const p of parts) {
    const sum = new Float64Array(N / 2);
    for (let at = Math.round(p.start * Rate); at + N < p.end * Rate; at += N) {
        const re = new Float64Array(N), im = new Float64Array(N);
        for (let i = 0; i < N; i++) re[i] = (music[2 * (at + i)] + music[2 * (at + i) + 1]) * (0.5 - 0.5 * Math.cos(2 * Math.PI * i / N));
        fft(re, im);
        for (let i = 0; i < N / 2; i++) sum[i] += re[i] ** 2 + im[i] ** 2;
    }
    const all = sum.reduce((a, b) => a + b), share = bands.map(([a, b]) => dB(sum.slice(Math.round(a * N / Rate), Math.round(b * N / Rate)).reduce((x, y) => x + y) / all));
    console.log(`  ${p.kind.padEnd(8)} ${share.map(x => x.toFixed(0).padStart(4)).join(' ')}`);
}
let clipped = 0;
for (const x of music) if (Math.abs(x) >= 0.999) clipped++;
must(!clipped, `${clipped} samples at full scale`);

const W = 1800, H = 570, L = 60, x = t => L + t / length * (W - L - 30), y = v => 60 - v / 50 * 430;
const path = c => 'M' + c.filter(p => p.t > 0.1).map(p => `${x(p.t).toFixed(1)},${y(Math.max(-50, p.M)).toFixed(1)}`).join('L');
let svg = `<svg xmlns="http://www.w3.org/2000/svg" width="${W}" height="${H}" font-family="Segoe UI,sans-serif" font-size="14"><rect width="100%" height="100%" fill="#fff"/><text x="${L}" y="24" font-size="18" fill="#222">Loudness against timing.txt, in LUFS over 400 ms. Red: hits. Dark grey: must be silent. Light grey: what sounds dies out.</text>`;
parts.forEach((p, i) => svg += `<rect x="${x(p.start)}" y="60" width="${x(p.end) - x(p.start)}" height="430" fill="${i % 2 ? '#e9edf5' : '#f5f6fa'}"/><text x="${x(p.start) + 5}" y="${i % 2 ? 484 : 466}" fill="#444">${p.kind}</text>`);
hushes.forEach(h => svg += `<rect x="${x(h.start)}" y="60" width="${x(h.end) - x(h.start)}" height="430" fill="#dcdcdc"/>`);
stills.forEach(h => svg += `<rect x="${x(h.start)}" y="60" width="${x(h.end) - x(h.start)}" height="430" fill="#b4b4b4"/>`);
for (let v = 0; v >= -50; v -= 10) svg += `<path d="M${L},${y(v)}H${W - 30}" stroke="#ccc"/><text x="${L - 34}" y="${y(v) + 5}" fill="#555">${v}</text>`;
for (let t = 0; t <= length; t += 5) svg += `<text x="${x(t) - 6}" y="512" fill="#555">${t}</text>`;
hits.forEach((h, i) => svg += `<path d="M${x(h.at)},60V490" stroke="#b3261e" stroke-dasharray="5 4"/><text x="${x(h.at) + 3}" y="${i % 2 ? 56 : 42}" fill="#b3261e">${h.kind} ${h.at}</text>`);
svg += `<path d="${path(M)}" fill="none" stroke="#1f2a44" stroke-width="2.2"/><text x="${L}" y="540" fill="#555">seconds</text></svg>`;
const page = os.tmpdir() + '/trailermusic/loudness.html', chrome = ['C:/Program Files/Google/Chrome/Application/chrome.exe', 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'].find(f => fs.existsSync(f));
fs.writeFileSync(page, `<!doctype html><body style="margin:0">${svg}`);
execFileSync(chrome, ['--headless=new', '--disable-gpu', '--no-first-run', '--hide-scrollbars', `--user-data-dir=${os.tmpdir()}/trailermusic/chrome`, `--window-size=${W},${H}`, `--screenshot=${folder}/loudness.png`, 'file:///' + page.replace(/\\/g, '/')], { stdio: 'ignore' });
execFileSync(F, ['-y', '-loglevel', 'error', '-i', folder + '/music.wav', '-lavfi', 'showspectrumpic=s=1600x600:legend=1:fscale=log:scale=log', '-frames:v', '1', folder + '/spectrum.png']);
console.log(wrong ? `${wrong} WRONG` : 'All good.');
process.exitCode = wrong ? 1 : 0;
