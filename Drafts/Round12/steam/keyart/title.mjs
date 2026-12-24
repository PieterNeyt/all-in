// Puts the name on the raw pictures: a dark side for the letters, light around the eyes, darker edges. Needs Chrome or Edge, and ffmpeg.
// node title.mjs <ffmpeg> <folder with the .raw.png> <folder for the result>      NAME="Haul|Inn" gives another name, | is a new line in the wide one.
import fs from 'fs';
import os from 'os';
import path from 'path';
import { execFileSync } from 'child_process';

const [ffmpeg, from, to] = process.argv.slice(2), name = (process.env.NAME ?? 'All|In').toUpperCase().split('|');
const font = fs.readFileSync(new URL('../../../../Assets/Resources/Fonts/Title.ttf', import.meta.url)).toString('base64');
const browser = ['C:/Program Files/Google/Chrome/Application/chrome.exe', 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'].find(f => fs.existsSync(f));
// Where the letters stand, and how large, in the picture of twice the size.
const place = {
    'skeleton wide': { x: 985, y: 345, size: 262 }, 'chair wide': { x: 980, y: 345, size: 270 }, 'smile wide': { x: 905, y: 135, size: 190, line: true },
    'skeleton tall': { x: 600, y: 1570, size: 385, line: true }, 'chair tall': { x: 600, y: 1570, size: 385, line: true }, 'smile tall': { x: 600, y: 1570, size: 385, line: true },
};
fs.mkdirSync(to, { recursive: true });
const temp = fs.mkdtempSync(path.join(os.tmpdir(), 'keyart-'));
for (const [key, p] of Object.entries(place)) {
    const raw = `${from}/${key}.raw.png`; if (!fs.existsSync(raw)) continue;
    const isTall = key.endsWith('tall'), [w, h] = isTall ? [1200, 1800] : [1232, 706], rows = p.line ? [name.join(' ')] : name;
    const letters = rows.map((r, i) => `<text x="${p.x}" y="${p.y + (i - (rows.length - 1) / 2) * p.size * 0.86}" dominant-baseline="central">${r}</text>`).join('');
    const dark = isTall ? 'linear-gradient(0deg,rgba(6,3,6,.96) 6%,rgba(6,3,6,.75) 20%,rgba(6,3,6,0) 40%)' : p.line ? 'radial-gradient(ellipse 420px 200px at 74% 20%,rgba(6,3,6,.85),rgba(6,3,6,0))' : 'linear-gradient(270deg,rgba(6,3,6,.93) 16%,rgba(6,3,6,.66) 36%,rgba(6,3,6,0) 56%)';
    const src = 'data:image/png;base64,' + fs.readFileSync(raw).toString('base64');
    fs.writeFileSync(`${temp}/a.html`, `<!DOCTYPE html><meta charset="utf-8"><style>@font-face{font-family:T;src:url(data:font/ttf;base64,${font})}body{margin:0;background:#000}div,img,svg{position:absolute;left:0;top:0;width:${w}px;height:${h}px}text{font:${p.size}px T;text-anchor:middle;letter-spacing:.02em}</style>
<img src="${src}" style="filter:contrast(1.14) saturate(1.12)"><img src="${src}" style="filter:brightness(.62) contrast(3.4) blur(16px);mix-blend-mode:screen;opacity:.42">
<div style="background:radial-gradient(ellipse at 45% 45%,rgba(0,0,0,0) 52%,rgba(0,0,0,.62) 100%)"></div><div style="background:${dark}"></div>
<svg viewBox="0 0 ${w} ${h}"><g fill="#efe4cb" stroke="#0a0406" stroke-width="${p.size * 0.09}" stroke-linejoin="round" paint-order="stroke">${letters}</g></svg>
<script>// A longer name becomes smaller.
document.fonts.load('40px T').then(() => { for (const t of document.querySelectorAll('text')) t.style.fontSize = ${p.size} * Math.min(1, ${isTall ? 1110 : p.line ? 540 : 430} / Math.max(...[...document.querySelectorAll('text')].map(x => x.getComputedTextLength()))) + 'px'; });</script>`);
    execFileSync(browser, ['--headless=new', '--disable-gpu', '--no-first-run', '--hide-scrollbars', '--force-device-scale-factor=1', `--user-data-dir=${temp}/profile`, `--window-size=${w + 200},${h + 300}`, '--virtual-time-budget=3000', `--screenshot=${temp}/a.png`, `file:///${temp.replace(/\\/g, '/')}/a.html`], { stdio: 'ignore' });
    execFileSync(ffmpeg, ['-y', '-loglevel', 'error', '-i', `${temp}/a.png`, '-vf', `crop=${w}:${h}:0:0,scale=${isTall ? '600:900' : '616:353'}:flags=lanczos`, `${to}/${key.replace(' wide', ' 616x353').replace(' tall', ' 600x900')}.png`]);
}
fs.rmSync(temp, { recursive: true, force: true });
