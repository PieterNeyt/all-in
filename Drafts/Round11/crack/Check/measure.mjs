// Peak, loudest 0.4 s, first and last sample, start and hardest moments of every wav: node measure.mjs <wavs>
import fs from 'fs'; import { execFileSync } from 'child_process';
for (const path of process.argv.slice(2)) {
  const b = fs.readFileSync(path), n = (b.length - 44) / 4, m = new Float64Array(n); let peak = 0, full = 0, jump = 0;
  for (let i = 0; i < n; i++) { const l = b.readInt16LE(44 + i * 4) / 32768, r = b.readInt16LE(46 + i * 4) / 32768; m[i] = (l + r) / 2; const p = Math.max(Math.abs(l), Math.abs(r)); peak = Math.max(peak, p); if (p > 0.99) full++; }
  let start = 0; while (Math.abs(m[start]) < peak * 0.1) start++;
  const text = execFileSync('ffmpeg', ['-v', 'quiet', '-i', path, '-af', 'apad=pad_dur=0.5,ebur128=metadata=1,ametadata=print:key=lavfi.r128.M:file=-', '-f', 'null', '-']).toString();
  const loud = Math.max(...[...text.matchAll(/M=(-?[\d.]+)/g)].map(x => +x[1]));
  const step = 480, e = []; for (let k = 0; k * step < n; k++) { let s = 0; for (let i = k * step; i < Math.min(n, (k + 1) * step); i++) s = Math.max(s, Math.abs(m[i])); e.push(s); }
  const hits = e.map((x, k) => [x, k]).filter(([x, k]) => x > peak * 0.35 && x > 1.8 * Math.max(e[k - 1] ?? 0, 0.001) || (k == 0 && x > peak * .35)).map(x => (x[1] / 100).toFixed(2));
  console.log(path.split('/').pop().padEnd(24), (n / 48000).toFixed(2) + ' s', 'peak', (20 * Math.log10(peak)).toFixed(1), 'loudest', loud.toFixed(1), 'full', full, 'first', Math.abs(m[0]).toFixed(4), 'last', Math.abs(m[n - 1]).toFixed(4), 'from', (start / 48).toFixed(1) + ' ms', 'hits', hits.slice(0, 14).join(' '));
}
