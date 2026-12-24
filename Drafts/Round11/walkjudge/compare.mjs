// compare.mjs <part>: the numbers of now beside those with the fixes.
import fs from 'fs';
const p = process.argv[2], read = f => new Map(fs.readFileSync(f, 'utf8').split(/\r?\n/).filter(l => l.includes(' | ')).slice(1).map(l => { const c = l.split('|').map(s => s.trim()), m = c[0].match(/^(.*?)\s+(\d+)%\s+(\d+)ms\s+(\S+)%$/); const ph = c[1].replace(/\s+odd\s+/, ' o'); return [m[1].replace(/\s+/g, ' '), { both: `${m[2]}%/${m[3]}/${m[4]}`, ph, st: c[2].replace(/\s+/g, ' '), arm: c[3].replace('arm', '').replace(/\s+/g, ' '), slip: c[4].replace('slip', '').replace(/\s+/g, ' '), knee: c[5].replace(/lock\s+/, '').replace(/\s+/g, ' '), bob: c[6].replace(/.*bob\s+/, ''), deep: c[7].replace(/deep\s*/, ''), th: c[8].replace(/thigh\s*/, '') }]; }));
const a = read(`${p}0.txt`), b = read(`${p}1.txt`);
console.log('case | both%/longest ms/hop% | phase | slip | bob | deep | thigh | arm | knee | steps');
for (const [k, x] of a) { const y = b.get(k); if (y) console.log(`${k.padEnd(20)}| ${x.both} -> ${y.both} | ${x.ph} -> ${y.ph} |${x.slip} ->${y.slip} | ${x.bob} -> ${y.bob} | ${x.deep} -> ${y.deep} | ${x.th} -> ${y.th} |${x.arm} ->${y.arm} | ${x.knee} -> ${y.knee} | ${y.st}`); }
