// Maakt alle blauwdrukken: node Blueprints/bron/maak.mjs [begin van een bestandsnaam ...]
// De tekst komt uit de json's hiernaast, de tekeningen komen uit de scènes die de code van het spel bouwt.
import fs from 'fs';
import os from 'os';
import path from 'path';
import { spawn } from 'child_process';
import { fileURLToPath } from 'url';
import { room, plan, section, through, esc, scales } from './tekening.mjs';
import { schema } from './schema.mjs';

const here = path.dirname(fileURLToPath(import.meta.url)), out = path.dirname(here), only = process.argv.slice(2);
// Name in the game, where the section is cut, and the height of a floor above when there is one.
const rooms = {
    '01 Hall': { name: 'Hall', way: 'west', at: 0, boven: 5.4 },
    '02 Bedroom': { name: 'Bedroom', way: 'north', at: -1 },
    '03 Entrance corridor': { name: 'Entrance corridor', way: 'west', at: 0 },
    '04 Arched corridor': { name: 'Arched corridor', way: 'west', at: 0 },
    '05 Library': { name: 'Library', way: 'west', at: 0, boven: 4.7 },
    '06 Shrinking corridor': { name: 'Shrinking corridor', way: 'west', at: 0 },
    '07 Bath house': { name: 'BathHouse', way: 'north', at: 0 },
    '08 Chair room': { name: 'Chair room', way: 'west', at: 0 },
    '09 Bent corridor': { name: 'Bent corridor', way: 'north', at: 4.25 },
    '10 Clock room': { name: 'Clock room', way: 'north', at: 0, boven: 3 },
    '11 Portrait gallery': { name: 'Portrait gallery', way: 'west', at: 0 },
    '12 Dining hall': { name: 'Dining hall', way: 'west', at: 0 },
};
const names = Object.keys(rooms), files = ['00 Overzicht', ...names], today = new Date().toLocaleDateString('nl-BE', { day: 'numeric', month: 'long', year: 'numeric' }), warnings = [];

// Half of the files write 1.55 m and half 1,55 m: in Dutch it is a comma.
const lees = file => JSON.parse(fs.readFileSync(file, 'utf8'), (_, v) => typeof v === 'string' ? v.replace(/(?<![\d.])(\d+)\.(\d+)(?![\d.]*\d)/g, '$1,$2').replace(/(\d) (s|m|cm|kg|m\/s)(?![\wà-ü])/g, '$1\u00a0$2') : v);

// ---- Pieces of a sheet
const svg = d => `<svg class="tekening" style="width:${d.w}mm;height:${d.h}mm" viewBox="0 0 ${d.w} ${d.h}">${d.svg}</svg>`;
const kop = t => `<h2>${esc(t)}</h2>`, stuk = (html, c = '') => `<div class="stuk ${c}">${html}</div>`, para = t => stuk(`<p>${esc(t)}</p>`), page = (title, html) => ({ title, html });
const lijst = (title, list) => list?.length ? kop(title) + list.map(t => stuk(`<p>${esc(t)}</p>`, 'streep')).join('') : '';
const regels = (title, list) => list?.length ? kop(title) + stuk('<b>Regel</b><b>Waarde</b><b>Bron</b>', 'regel eerste') + list.map(r => stuk(`<span>${esc(r.regel)}</span><strong>${esc(r.waarde)}</strong><i>${esc(r.bron)}</i>`, 'regel')).join('') : '';
const stappen = (title, list) => list?.length ? kop(title) + list.map((s, i) => stuk(`<em>${i + 1}</em><div><b>${esc(s.titel)}</b><p>${esc(s.wat)}</p><p class="reactie">${esc(s.reactie)}</p></div>`, 'stap')).join('') : '';
const tabel = (title, head, rows) => kop(title) + [head, ...rows].map((row, i) => stuk(row.map(q => `<span>${esc(q)}</span>`).join(''), `tabel k${row.length}${i ? '' : ' eerste'}`)).join('');
const maat = v => (Math.round(v * 100) / 100 || 0).toFixed(2).replace('.', ','), plekken = (title, what, list) => tabel(title, [what, 'x', 'hoogte', 'z'], list.map(p => [p.name, ...p.at.map(maat)]));
const stroom = (html, columns, style = '') => `<div class="stroom" style="column-count:${columns};${style}">${html}</div>`;
const naast = (left, width, right) => `<div class="naast"><div style="width:${width}mm">${left}</div><div class="kolom">${right}</div></div>`;
const tekens = `<div class="tekens"><span><svg viewBox="0 0 8 4"><path class="snee" d="M0.3 0.6H7.7V3.4H0.3Z"/></svg>doorgesneden muur</span><span><svg viewBox="0 0 8 4"><path class="draai" d="M1 3.6A5 5 0 0 1 6 0.4"/></svg>draai van de deur</span><span><svg viewBox="0 0 8 4"><g class="lamp" transform="translate(4 2)"><circle r="1.05"/><path d="M-0.74 -0.74L0.74 0.74M-0.74 0.74L0.74 -0.74"/></g></svg>lamp</span><span><svg viewBox="0 0 8 4"><path class="loop" d="M0 2H8"/></svg>looplijn</span></div>`;

// Whatever else is in a file, by its shape.
const Names = { deurenPerUur: 'Deuren van de grote hal per uur', kasteel: 'Het kasteel', samen: 'Samen spelen', host: 'De host', verloop: 'Verloop van het spel' };
const naam = k => Names[k] ?? k[0].toUpperCase() + k.slice(1).replace(/([A-Z])/g, ' $1').toLowerCase();
function anders(key, value, title = naam(key)) {
    if (Array.isArray(value)) {
        if (!value.length) return '';
        if (value.every(v => typeof v !== 'object')) return lijst(title, value);
        if (value[0].regel) return regels(title, value);
        const keys = Object.keys(value[0]), say = q => q === true ? 'ja' : q === false ? 'nee' : q === '' ? 'geen' : String(q);
        if (keys.length <= 5 && value.every(v => Object.values(v).every(q => say(q).length < 45))) return tabel(title, keys, value.map(v => keys.map(k => say(v[k]))));
        return kop(title) + value.map((v, i) => stuk(`<em>${i + 1}</em><div>${Object.entries(v).map(([k, q], j) => j ? `<p><small>${esc(k)}</small> ${esc(q)}</p>` : `<b>${esc(q)}</b>`).join('')}</div>`, 'stap')).join('');
    }
    if (value && typeof value === 'object') return Object.entries(value).map(([k, v]) => anders(k, v, k === 'uitleg' ? title : `${title}: ${naam(k).toLowerCase()}`)).join('');
    return kop(title) + para(value);
}

// ---- Sheets
function kamerBladen(j, file) {
    const set = rooms[file], r = room(set.name), points = j.punten ?? [], wijd = 283, d = plan(r, { points, line: j.looplijn, fit: [170, 172] });
    for (const w of through(r, j)) warnings.push(w);
    const legenda = points.length ? kop('Punten op de plattegrond') + points.map(p => stuk(`<em>${p.nr}</em><div><b>${esc(p.titel)}</b><p>${esc(p.uitleg)}</p></div>`, 'stap punten')).join('') : '';
    const maten = kop('Maten') + para(`Buitenmaat ${maat(r.size.x1 - r.size.x0)} bij ${maat(r.size.z1 - r.size.z0)} m, hoogte ${maat(r.size.y1)} m. ${r.lamps.length} lampen. Nulpunt (x 0, z 0): ${r.name === 'Hall' ? 'bij de voordeur' : 'het midden van de buitenmaat'}. Doorgesneden op 1,70 m hoogte.`);
    const bladen = [page(`Plattegrond 1:${d.scale}`, naast(svg(d), d.w, tekens + stroom(kop('In het kort') + para(j.inHetKort) + legenda + maten + kop('Deuren, midden van het gat') + para(r.ports.map(p => `${p.name}: x\u00a0${maat(p.at[0])}, z\u00a0${maat(p.at[2])}${p.at[1] > 0.1 ? `, op ${maat(p.at[1])}\u00a0m hoogte` : ''}`).join('. ') + '.'), wijd - d.w > 141 ? 2 : 1)))];
    if (set.boven) {
        const b = plan(r, { points, cut: set.boven + 1.7, floor: set.boven, scale: d.scale });
        bladen.push(page(`Plattegrond boven 1:${b.scale}`, naast(svg(b), b.w, tekens + stroom(kop('De verdieping') + para(`Dezelfde kamer, doorgesneden op ${maat(set.boven + 1.7)} m. De vloer boven ligt op ongeveer ${maat(set.boven)} m. Door het open midden is de begane grond te zien. De nummers zijn die van de plattegrond beneden.`) + (r.spots.length ? plekken('Plekken met een naam in de code (m)', 'plek', r.spots) : plekken('Lampen in de code (m)', 'lamp', r.lamps)), r.spots.length ? 1 : 2))));
    }
    const s = section(r, { way: set.way, cut: set.at, points, fit: [wijd, 104] }), kijk = set.way === 'west' ? `Doorsnede over de lengte (z), op x ${maat(set.at)}, kijkend naar links op de plattegrond.` : `Doorsnede over de breedte (x), op z ${maat(set.at)}, kijkend naar boven op de plattegrond.`;
    const opbouw = lijst('Opbouw', j.opbouw) + lijst('Waarom zo', j.waarom), beeld = `${svg(s)}<p class="onder">${kijk}</p>`;
    bladen.push(page(`Doorsnede 1:${s.scale}`, s.w < 150 ? naast(beeld, s.w, stroom(opbouw, 1)) : `<div class="midden">${beeld}</div>${stroom(opbouw, 2)}`));
    return [...bladen, ...tekstBladen(j)];
}

const known = 'nr naam model inHetKort opbouw waarom stappen regels fout klaar oplossing punten looplijn flow vragen'.split(' ');
function tekstBladen(j) {
    const f = schema(j.flow, 164, 174);
    for (const m of f.missed) warnings.push(`geen vrije plaats voor de pijltekst ${m}`);
    return [
        page('Flow en stappen', naast(svg(f), 164, stroom(stappen('Stappen', j.stappen), 1))),
        ...Object.keys(j).filter(k => !known.includes(k)).map(k => page(naam(k), j[k].kamers
            ? naast(`${svg(ring(j[k].kamers))}<p class="onder">De ring om zes uur. Elk uur schuiven de kamers een plaats door, de eetzaal niet.</p>`, 128, stroom(anders(k, j[k]), 1)) : stroom(anders(k, j[k]), 2))),
        page('Regels en nakijken', stroom(regels('Regels met hun waarde in de code', j.regels) + lijst('Als het misgaat', j.fout) + kop('Klaar') + para(j.klaar) + lijst('Vragen bij het nakijken', j.vragen), 2)),
        page('SPOILER: de oplossing', `<div class="spoiler"><h1>SPOILER</h1><p class="let">Lees dit pas na het zelf spelen.</p>${stroom([j.oplossing].flat().flatMap(t => t.split(/(?<=[a-z)\d]{2}\.) (?=[A-Z])/)).map(para).join(''), 1)}</div>`),
    ];
}

// The rooms around the hall as they lie at six: a room stands at its number plus the hour, as on a clock.
function ring(list) {
    const c = [64, 62], at = (n, r) => [c[0] + Math.sin(n * Math.PI / 6) * r, c[1] - Math.cos(n * Math.PI / 6) * r], f = n => n.toFixed(2);
    const text = (x, y, t, size, k = '') => `<text class="${k}" x="${f(x)}" y="${f(y)}" font-size="${size}" text-anchor="middle">${esc(t)}</text>`;
    let s = `<circle class="maat" cx="64" cy="62" r="52"/><circle class="blok" cx="64" cy="62" r="13"/>${text(64, 63, 'Grote hal', 3.6)}`;
    for (const [name, n, far] of [['links', 9, 25], ['linksboven', 11, 34], ['rechtsboven', 12, 24], ['rechts', 3, 25]]) { const a = at(n, 13), b = at(n, n % 6 ? n === 11 ? 45 : 41 : 45), m = at(n, far); s += `<path class="lijn" d="M${a.map(f).join(' ')}L${b.map(f).join(' ')}"/><rect class="wit" x="${f(m[0] - 8.5)}" y="${f(m[1] - 2)}" width="17" height="4"/>${text(m[0], m[1] + 1, name, 2.8, 'bij')}`; }
    for (const k of list) {
        const isDining = k.nummer === 12, spot = isDining ? 3 : (k.nummer + 6) % 12;
        // The dining hall never moves; whoever comes round there lies behind it.
        const p = !isDining && spot === 3 ? [86, 78] : at(spot, 52), words = [String(k.nummer), ...(k.naam === 'Bedroom of the friends' ? ['Bedroom of', 'the friends'] : k.naam.split(' '))];
        s += `<rect class="blok ${isDining ? 'klaar' : k.spel ? 'start' : 'stap'}" x="${f(p[0] - 10.5)}" y="${f(p[1] - 6)}" width="21" height="12" rx="1"/>${words.map((t, i) => text(p[0], p[1] + 1 + (i - (words.length - 1) / 2) * 3.5, t, 3, isDining ? 'in klaar' : 'in')).join('')}`;
    }
    return { svg: `${s}${text(64, 125, 'Dikke rand: kamer met een spel. Geel: de eetzaal.', 3)}`, w: 128, h: 127 };
}

// All of them next to each other, at the largest scale that fits on one sheet.
function samen() {
    const W = 283, H = 168, air = 4, head = 6;
    for (const scale of scales.filter(s => s >= 150)) {
        const all = names.map(n => ({ n, ...plan(room(rooms[n].name), { isSmall: true, scale }) })).map(d => ({ ...d, w0: Math.max(d.w, 30) + air, h0: d.h + head + 2 }));
        // Which ones stand above each other: every way to fill the columns is tried until the narrowest is left.
        let columns = null, wide = W + 0.01;
        const fill = (left, made, used) => {
            if (used >= wide) return;
            if (!left.length) { [columns, wide] = [made.map(c => ({ ...c, list: [...c.list] })), used]; return; }
            const [d, ...others] = left;
            for (const c of made) if (c.h + d.h0 <= H) fill(others, made.map(o => o === c ? { list: [...c.list, d], w: Math.max(c.w, d.w0), h: c.h + d.h0 } : o), used + Math.max(0, d.w0 - c.w));
            if (d.h0 <= H) fill(others, [...made, { list: [d], w: d.w0, h: d.h0 }], used + d.w0);
        };
        fill([...all].sort((a, b) => b.w0 - a.w0), [], 0);
        if (!columns) continue;
        columns.forEach(c => c.list.sort((a, b) => a.n.localeCompare(b.n)));
        columns.sort((a, b) => a.list[0].n.localeCompare(b.list[0].n));
        const gap = (W - wide) / columns.length;
        let x = 0, s = '';
        for (const c of columns) {
            let y = 0;
            for (const d of c.list) { const mid = x + (c.w + gap) / 2; s += `<text x="${mid.toFixed(2)}" y="${(y + 4).toFixed(2)}" font-size="3.2" text-anchor="middle">${esc(d.n)}</text><g transform="translate(${(mid - d.w / 2).toFixed(2)} ${(y + head).toFixed(2)})">${d.svg}</g>`; y += d.h + head + 2 + Math.min(12, (H - c.h) / c.list.length); }
            x += c.w + gap;
        }
        return page(`Alle plattegronden 1:${scale}`, `${svg({ svg: s, w: W, h: H })}<p class="onder">Allemaal op dezelfde schaal en met z naar boven. 10 meter is op dit blad ${(1000 / scale).toFixed(1).replace('.', ',')} cm.</p>`);
    }
    throw new Error('De plattegronden passen niet samen op een blad.');
}

const style = fs.readFileSync(path.join(here, 'stijl.css'), 'utf8');
function boek(j, file) {
    const bladen = rooms[file] ? kamerBladen(j, file) : [page('Overzicht', stroom(kop('In het kort') + para(j.inHetKort) + lijst('Opbouw', j.opbouw) + lijst('Waarom zo', j.waarom), 2)), samen(), ...tekstBladen(j)];
    const bron = rooms[file] ? `Assets/Editor/Models/${j.model}.cs` : 'Assets/Scripts en Assets/Editor';
    return `<!DOCTYPE html><html lang="nl"><meta charset="utf-8"><title>${esc(file)}</title><style>${style}</style><body>${bladen.map(p => `<section><header><b>${esc(j.nr)}</b><h1>${esc(j.naam)}</h1><span class="wat">${esc(p.title)}</span></header><main>${p.html}</main><footer><span>All In, blauwdrukken</span><span>Bron: ${esc(bron)}</span><span>${today}</span><span class="nummer"></span></footer></section>`).join('')}</body></html>`;
}

// ---- In the browser: what does not fit moves to a next sheet, and then everything is looked over.
async function vul() {
    await document.fonts.ready;
    const over = s => s.scrollWidth > s.clientWidth + 1 || s.scrollHeight > s.clientHeight + 1;
    for (const s of document.querySelectorAll('.stroom')) {
        for (const size of [11, 10.5, 10, 9.5, 9, 8.6, 8.2]) { s.style.fontSize = `${size}pt`; if (!over(s)) break; }
        // It takes a second sheet anyway: then in letters that read well.
        if (over(s)) s.style.fontSize = '9.5pt';
        for (let now = s; over(now);) {
            const old = now.closest('section'), sheet = old.cloneNode(true), next = document.createElement('div'), title = sheet.querySelector('.wat');
            next.className = 'stroom';
            Object.assign(next.style, { columnCount: 2, fontSize: '10pt' });
            if (!title.textContent.endsWith('vervolg')) title.textContent += ', vervolg';
            sheet.querySelector('main').replaceChildren(next);
            old.after(sheet);
            while (over(now)) next.prepend(now.lastElementChild);
            while (now.lastElementChild?.matches('h2, .eerste')) next.prepend(now.lastElementChild);
            if (!now.children.length) throw new Error('Een stuk tekst is te lang voor een blad.');
            if (!next.firstElementChild.matches('h2')) {
                const again = [...now.querySelectorAll('h2')].pop().cloneNode(true);
                if (!again.textContent.endsWith('(vervolg)')) again.textContent += ' (vervolg)';
                next.prepend(again);
            }
            now = next;
        }
    }
    const sheets = [...document.querySelectorAll('section')], wrong = [];
    sheets.forEach((s, i) => {
        s.querySelector('.nummer').textContent = `blad ${i + 1} van ${sheets.length}`;
        const paper = s.getBoundingClientRect(), main = s.querySelector('main').getBoundingClientRect(), found = [], walk = document.createTreeWalker(s, NodeFilter.SHOW_TEXT);
        for (let n; (n = walk.nextNode());) {
            if (!n.textContent.trim()) continue;
            const range = document.createRange();
            range.selectNodeContents(n);
            for (const b of range.getClientRects()) found.push({ n, t: n.textContent.trim().slice(0, 40), x0: b.left, x1: b.right, y0: b.top + b.height * 0.22, y1: b.bottom - b.height * 0.22 });
        }
        for (const a of found) { const box = a.n.parentElement.closest('main') ? main : paper; if (a.x0 < box.left - 1 || a.x1 > box.right + 1 || a.y0 < box.top - 1 || a.y1 > box.bottom + 1) wrong.push(`blad ${i + 1}: buiten het blad: ${a.t}`); }
        found.forEach((p, a) => found.slice(a + 1).forEach(q => { if (p.n !== q.n && p.x0 < q.x1 - 0.7 && q.x0 < p.x1 - 0.7 && p.y0 < q.y1 - 0.7 && q.y0 < p.y1 - 0.7) wrong.push(`blad ${i + 1}: over elkaar: ${p.t} / ${q.t}`); }));
        // Words in a block of the flow chart stay inside it.
        for (const t of s.querySelectorAll('text.in')) { const b = t.getBoundingClientRect(), mid = [(b.left + b.right) / 2, (b.top + b.bottom) / 2]; if (![...t.parentElement.querySelectorAll('.blok')].some(k => { const o = k.getBoundingClientRect(); return o.left < mid[0] && o.right > mid[0] && o.top < mid[1] && o.bottom > mid[1] && b.left > o.left + 2 && b.right < o.right - 2; })) wrong.push(`blad ${i + 1}: steekt uit het blok: ${t.textContent}`); }
    });
    return { wrong, count: sheets.length };
}

const browser = ['C:/Program Files/Google/Chrome/Application/chrome.exe', 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'].find(f => fs.existsSync(f));
if (!browser) throw new Error('Chrome of Edge is nodig.');
const work = fs.mkdtempSync(path.join(os.tmpdir(), 'blauwdruk-'));
const chrome = spawn(browser, ['--headless=new', '--disable-gpu', '--no-first-run', '--remote-debugging-port=0', `--user-data-dir=${path.join(work, 'profile')}`, 'about:blank'], { stdio: ['ignore', 'ignore', 'pipe'] });
let ws, id = 0;
const waiting = new Map(), rest = ms => new Promise(r => setTimeout(r, ms));
const ask = (method, params = {}) => new Promise((ok, no) => { waiting.set(++id, [ok, no]); ws.send(JSON.stringify({ id, method, params })); });
const run = async expression => {
    const r = await ask('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true });
    if (r.exceptionDetails) throw new Error(r.exceptionDetails.exception?.description ?? r.exceptionDetails.text);
    return r.result.value;
};
async function open() {
    const port = await new Promise((ok, no) => {
        let text = '';
        chrome.stderr.on('data', d => { const m = (text += d).match(/DevTools listening on ws:\/\/127\.0\.0\.1:(\d+)/); if (m) ok(m[1]); });
        chrome.once('exit', () => no(new Error('De browser stopte: ' + text)));
    });
    for (let i = 0; !ws; i++) {
        const p = (await (await fetch(`http://127.0.0.1:${port}/json`)).json()).find(p => p.type === 'page');
        if (p) ws = new WebSocket(p.webSocketDebuggerUrl);
        else if (i > 100) throw new Error('De browser toont geen blad.');
        else await rest(100);
    }
    await new Promise((ok, no) => { ws.onopen = ok; ws.onerror = () => no(new Error('Geen verbinding met de browser.')); });
    ws.onmessage = m => {
        const d = JSON.parse(m.data), w = waiting.get(d.id);
        if (!w) return;
        waiting.delete(d.id);
        if (d.error) w[1](new Error(d.error.message)); else w[0](d.result);
    };
}

try {
    await open();
    for (const name of files.filter(n => !only.length || only.some(o => n.startsWith(o)))) {
        const from = path.join(here, `${name}.json`), sheet = path.join(work, `${name}.html`);
        if (!fs.existsSync(from)) { console.log(`${name}: er is geen json`); process.exitCode = 1; continue; }
        warnings.length = 0;
        fs.writeFileSync(sheet, boek(lees(from), name));
        await ask('Page.navigate', { url: 'file:///' + encodeURI(sheet.replace(/\\/g, '/')) });
        for (let i = 0; !await run(`document.readyState === 'complete' && document.title === ${JSON.stringify(name)}`); i++) { if (i > 300) throw new Error(`${name} laadt niet.`); await rest(50); }
        const { wrong, count } = await run(`(${vul})()`), { data } = await ask('Page.printToPDF', { printBackground: true, preferCSSPageSize: true });
        fs.writeFileSync(path.join(out, `${name}.pdf`), Buffer.from(data, 'base64'));
        console.log(`${name}.pdf: ${count} bladen, ${(data.length * 0.75 / 1e6).toFixed(1)} MB${[...wrong, ...warnings].map(w => '\n    ' + w).join('')}`);
    }
} finally {
    ws?.close();
    if (chrome.exitCode === null) { const gone = new Promise(r => chrome.once('exit', r)); chrome.kill(); await gone; }
    fs.rmSync(work, { recursive: true, force: true, maxRetries: 20, retryDelay: 200 });
}
