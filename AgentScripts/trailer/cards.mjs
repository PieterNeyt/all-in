// Draws the title cards and the words that are said, in a browser without a window and without the graphics card. What does not fit in the safe area stops it.
// cards.mjs stills <folder>
// cards.mjs film <ffmpeg> <folder> <width>x<height> [name ...]
// cards.mjs words <folder> <width>x<height>
import http from 'http';
import fs from 'fs';
import os from 'os';
import path from 'path';
import { spawn } from 'child_process';
import { once } from 'events';
import { fileURLToPath } from 'url';
import { shots, lines, cards as rows } from './plan.mjs';

const here = path.dirname(fileURLToPath(import.meta.url));
let root = here;
while (!fs.existsSync(path.join(root, 'ProjectSettings/ProjectVersion.txt'))) root = path.dirname(root);
const [task, ...args] = process.argv.slice(2);
const files = {
    '/': [path.join(here, 'cards.html'), 'text/html'],
    '/font/Title.ttf': [path.join(root, 'Assets/Resources/Fonts/Title.ttf'), 'font/ttf'],
    '/font/Words.ttf': [path.join(root, 'Assets/Resources/Fonts/Words.ttf'), 'font/ttf'],
};
for (const [file] of Object.values(files)) if (!fs.existsSync(file)) throw new Error(`Missing: ${file}`);
const browser = ['C:/Program Files/Google/Chrome/Application/chrome.exe', 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'].find(f => fs.existsSync(f));
if (!browser) throw new Error('Chrome or Edge is needed for the cards.');

const server = http.createServer((q, r) => {
    const f = files[q.url];
    if (!f) { r.writeHead(404).end(); return; }
    r.writeHead(200, { 'content-type': f[1] });
    fs.createReadStream(f[0]).pipe(r);
}).listen(0, '127.0.0.1');
await once(server, 'listening');
const profile = fs.mkdtempSync(path.join(os.tmpdir(), 'trailercards-'));
const chrome = spawn(browser, ['--headless=new', '--disable-gpu', '--no-first-run', '--remote-debugging-port=0', `--user-data-dir=${profile}`, `http://127.0.0.1:${server.address().port}/`], { stdio: ['ignore', 'ignore', 'pipe'] });

let ws, id = 0;
const waiting = new Map(), rest = ms => new Promise(r => setTimeout(r, ms));
const ask = (method, params = {}) => new Promise((ok, no) => { waiting.set(++id, [ok, no]); ws.send(JSON.stringify({ id, method, params })); });
const run = async code => {
    const r = await ask('Runtime.evaluate', { expression: code, awaitPromise: true, returnByValue: true });
    if (r.exceptionDetails) throw new Error(r.exceptionDetails.exception?.description ?? r.exceptionDetails.text);
    return r.result.value;
};
const picture = async kind => Buffer.from((await run(`data('${kind}')`)).split(',')[1], 'base64');

async function open() {
    const port = await new Promise((ok, no) => {
        let text = '';
        chrome.stderr.on('data', d => { const m = (text += d).match(/DevTools listening on ws:\/\/127\.0\.0\.1:(\d+)/); if (m) ok(m[1]); });
        chrome.once('exit', () => no(new Error('The browser stopped: ' + text)));
    });
    for (let i = 0; !ws; i++) {
        const page = (await (await fetch(`http://127.0.0.1:${port}/json`)).json()).find(p => p.type === 'page');
        if (page) ws = new WebSocket(page.webSocketDebuggerUrl);
        else if (i > 100) throw new Error('The browser shows no page.');
        else await rest(100);
    }
    await new Promise((ok, no) => { ws.onopen = ok; ws.onerror = () => no(new Error('No connection with the browser.')); });
    ws.onmessage = m => {
        const d = JSON.parse(m.data), w = waiting.get(d.id);
        if (!w) return;
        waiting.delete(d.id);
        if (d.error) w[1](new Error(d.error.message)); else w[0](d.result);
    };
    for (let i = 0; !await run('typeof begin === "function"'); i++) { if (i > 100) throw new Error('cards.html did not start.'); await rest(100); }
}

const cards = shots.filter(s => s.set === 'Card');
const begin = (w, h) => run(`begin(${w}, ${h})`);
const card = (s, t) => run(`show(${JSON.stringify(s.name)}, ${JSON.stringify(rows[s.name] ?? [])}, ${t}, ${s.end - s.start})`);
const size = text => { const m = /^(\d+)x(\d+)$/.exec(text); if (!m) throw new Error(`Not a size: ${text}`); return [+m[1], +m[2]]; };

const tasks = {
    async stills(folder) {
        await begin(1920, 1080);
        fs.mkdirSync(folder, { recursive: true });
        for (const s of cards.filter(s => rows[s.name])) {
            await card(s, (s.end - s.start) / 2);
            fs.writeFileSync(`${folder}/${s.name}.png`, await picture('image/png'));
        }
    },
    async film(ffmpeg, folder, wanted, ...only) {
        await begin(...size(wanted));
        fs.mkdirSync(folder, { recursive: true });
        for (const s of cards.filter(s => !only.length || only.some(n => s.name.startsWith(n)))) {
            const file = path.join(folder, s.name + '.mp4'), busy = path.join(folder, 'busy card.mp4'), frames = Math.round((s.end - s.start) * 60);
            const film = spawn(ffmpeg, ['-y', '-loglevel', 'error', '-f', 'image2pipe', '-c:v', 'mjpeg', '-r', '60', '-i', '-',
                '-vf', 'scale=in_range=pc:out_range=tv:in_color_matrix=bt601:out_color_matrix=bt709,format=yuv420p,setparams=color_primaries=bt709:color_trc=bt709:colorspace=bt709:range=tv:chroma_location=left',
                '-c:v', 'libx264', '-preset', 'veryfast', '-crf', '10', '-bf', '0', '-r', '60', '-video_track_timescale', '60000', busy], { stdio: ['pipe', 'inherit', 'inherit'] });
            const done = once(film, 'exit');
            for (let i = 0; i < frames; i++) {
                await card(s, i / 60);
                if (!film.stdin.write(await picture('image/jpeg'))) await once(film.stdin, 'drain');
            }
            film.stdin.end();
            if ((await done)[0] !== 0) throw new Error(`ffmpeg stopped at ${s.name}.`);
            fs.renameSync(busy, file);
        }
        console.log(`${cards.length} cards`);
    },
    // One picture for each line, whole at once, and a list with how long each of them stays.
    async words(folder, wanted) {
        await begin(...size(wanted));
        fs.mkdirSync(folder, { recursive: true });
        await run('says("")');
        fs.writeFileSync(`${folder}/none.png`, await picture('image/png'));
        let list = 'ffconcat version 1.0\n', now = 0;
        const stay = (file, until) => { const f = Math.round(until * 60) - now; if (f > 0) list += `file '${file}'\nduration ${(f / 60).toFixed(6)}\n`; now += Math.max(0, f); };
        for (const [i, l] of lines.entries()) {
            await run(`says(${JSON.stringify(l.text)}, ${!l.who})`);
            fs.writeFileSync(`${folder}/${i}.png`, await picture('image/png'));
            stay('none.png', l.start);
            stay(`${i}.png`, l.start + l.stays);
        }
        stay('none.png', shots.at(-1).end);
        fs.writeFileSync(`${folder}/list.txt`, list + "file 'none.png'\n");
    },
};

try {
    if (!tasks[task]) throw new Error('Say stills, film or words.');
    await open();
    await tasks[task](...args);
} finally {
    ws?.close();
    chrome.kill();
    server.close();
    if (chrome.exitCode === null && chrome.signalCode === null) await once(chrome, 'exit');
    fs.rmSync(profile, { recursive: true, force: true, maxRetries: 20, retryDelay: 200 });
}
