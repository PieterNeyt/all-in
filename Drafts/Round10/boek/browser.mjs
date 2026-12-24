// Een eigen Chrome zonder venster: om te drukken en om beelden te maken.
import fs from 'fs';
import os from 'os';
import path from 'path';
import { spawn } from 'child_process';

const Browser = 'C:/Program Files/Google/Chrome/Application/chrome.exe';

export async function open(doe) {
    const work = fs.mkdtempSync(path.join(os.tmpdir(), 'boek-'));
    const chrome = spawn(Browser, ['--headless=new', '--disable-gpu', '--no-first-run', '--allow-file-access-from-files', '--hide-scrollbars', '--remote-debugging-port=0', `--user-data-dir=${path.join(work, 'profile')}`, 'about:blank'], { stdio: ['ignore', 'ignore', 'pipe'] });
    let ws, id = 0;
    const waiting = new Map(), rest = ms => new Promise(r => setTimeout(r, ms));
    const ask = (method, params = {}) => new Promise((ok, no) => { waiting.set(++id, [ok, no]); ws.send(JSON.stringify({ id, method, params })); });
    const run = async expression => {
        const r = await ask('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true });
        if (r.exceptionDetails) throw new Error(r.exceptionDetails.exception?.description ?? r.exceptionDetails.text);
        return r.result.value;
    };
    const go = async url => {
        await ask('Page.navigate', { url });
        for (let i = 0; !await run(`document.readyState === 'complete' && location.href === ${JSON.stringify(url)}`); i++) { if (i > 600) throw new Error(`Laadt niet: ${url}`); await rest(50); }
        await run('document.fonts.ready.then(() => 1)');
    };
    try {
        const port = await new Promise((ok, no) => {
            let said = '';
            chrome.stderr.on('data', d => { const m = (said += d).match(/DevTools listening on ws:\/\/127\.0\.0\.1:(\d+)/); if (m) ok(m[1]); });
            chrome.once('exit', () => no(new Error('De browser stopte: ' + said)));
        });
        for (let i = 0; !ws; i++) {
            const p = (await (await fetch(`http://127.0.0.1:${port}/json`)).json()).find(p => p.type === 'page');
            if (p) ws = new WebSocket(p.webSocketDebuggerUrl);
            else if (i > 100) throw new Error('De browser toont geen blad.');
            else await rest(100);
        }
        await new Promise((ok, no) => { ws.onopen = ok; ws.onerror = () => no(new Error('Geen verbinding met de browser.')); });
        ws.onmessage = m => { const d = JSON.parse(m.data), w = waiting.get(d.id); if (!w) return; waiting.delete(d.id); if (d.error) w[1](new Error(d.error.message)); else w[0](d.result); };
        return await doe({ ask, run, go, rest });
    } finally {
        ws?.close();
        if (chrome.exitCode === null) { const gone = new Promise(r => chrome.once('exit', r)); chrome.kill(); await gone; }
        fs.rmSync(work, { recursive: true, force: true, maxRetries: 20, retryDelay: 200 });
    }
}
