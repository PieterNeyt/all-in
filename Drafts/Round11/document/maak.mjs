// Maakt "All In verbeterplan.pdf": node Drafts/Round10/document/maak.mjs
// Tekst en cijfers: inhoud.json. Foto's: beelden/. Foto's van de nieuwe versie: beelden/na/<naam>.jpg of .png.
import fs from 'fs';
import os from 'os';
import path from 'path';
import { spawn } from 'child_process';
import { fileURLToPath, pathToFileURL } from 'url';

const here = path.dirname(fileURLToPath(import.meta.url)), j = JSON.parse(fs.readFileSync(path.join(here, 'inhoud.json'), 'utf8'));
const esc = t => String(t).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/(\d) (fps|minuten|seconden|milliseconden|miljoen)/g, '$1&nbsp;$2');
const nl = n => String(n).replace('.', ',');
const Stand = { nu: 'bezig', voorstel: 'moet nog', klaar: 'klaar' }, Erg = ['', 'kost weinig tijd', 'kost tijd', 'kost de meeste tijd'];

const foto = naam => {
    const f = path.join(here, '../../Round10/document/beelden', `${naam}.jpg`);
    if (!fs.existsSync(f)) throw new Error(`Foto ontbreekt: ${f}`);
    return pathToFileURL(f).href;
};
const naFoto = naam => ['jpg', 'png'].map(e => path.join(here, 'beelden', 'na', `${naam}.${e}`)).find(f => fs.existsSync(f));
const img = (naam, positie = '50% 50%') => `<img src="${foto(naam)}" style="object-position:${positie}">`;

// ---- Pieces
const kaars = aan => `<svg viewBox="0 0 24 50">${aan ? '<path d="M12 0C18 9 18 15 12 18C6 15 6 9 12 0Z" fill="#e2574a"/>' : ''}<rect x="6" y="20" width="12" height="28" fill="${aan ? '#ece1c8' : 'none'}" stroke="${aan ? '#ece1c8' : '#7d6a58'}" stroke-width="2.5"/></svg>`;
const kaarsen = n => `<span class="kaarsen">${[1, 2, 3].map(i => kaars(i <= n)).join('')}</span>`;
const stand = s => s ? `<span class="stand ${s}">${Stand[s]}</span>` : '';
const punt = (p, i) => `<div class="punt"><b>${i + 1}</b><div><h3>${esc(p.t)}</h3><p class="wat">${esc(p.wat)}</p>${p.doe ? `<p class="doe">${esc(p.doe)}</p>` : ''}<div class="onderaan">${p.erg ? kaarsen(p.erg) : ''}<span>${Erg[p.erg]}</span>${stand(p.status)}</div></div></div>`;
const punten = list => list.map(punt).join('');
const merken = (list, nr) => list.map((p, i) => p.op?.[0] === nr ? `<div class="merk" style="left:${p.op[1]}%;top:${p.op[2]}%">${i + 1}</div>` : '').join('');
const voet = b => b.voet ? `<div class="voet">${esc(b.voet)}</div>` : '';
const kop = b => `<h1>${esc(b.titel)}</h1>`;
const maat = m => { const n = { klein: 1, middel: 2, groot: 3 }[m]; return `<span class="maat">${[1, 2, 3].map(i => `<i class="${i <= n ? 'vol2' : ''}"></i>`).join('')}&nbsp;${m}</span>`; };

// ---- Drawings
const text = (x, y, t, o = {}) => `<text x="${x}" y="${y}" font-size="${o.s ?? 3.3}" fill="${o.f ?? '#b8a88c'}" text-anchor="${o.a ?? 'start'}">${esc(t)}</text>`;
function curve(g, max) {
    const X = m => 1 + m / max * 271, Y = v => 57 - v * 4.4, p = g.punten.map(([m, v]) => [X(m), Y(v)]), base = Y(0);
    let line = `M${p[0]}`;
    // Monotone in time, so a peak stays where it was put.
    for (let i = 1; i < p.length; i++) { const h = (p[i][0] - p[i - 1][0]) / 2; line += `C${p[i - 1][0] + h} ${p[i - 1][1]} ${p[i][0] - h} ${p[i][1]} ${p[i]}`; }
    const ends = X(g.delen.at(-1)[2]);
    return `<svg viewBox="0 0 273 75">${text(0, 5, g.naam, { s: 5.6, f: '#ece1c8' })}${text(0, 10.6, g.duur, { s: 3.7 })}
        <path d="${line}L${ends} ${base}L${X(0)} ${base}Z" fill="#8c1c22" fill-opacity="0.32"/><path d="${line}" fill="none" stroke="#e2574a" stroke-width="0.8" stroke-linecap="round"/>
        ${g.delen.map(([naam, a, b], i) => `<rect x="${X(a) + 0.25}" y="58.4" width="${X(b) - X(a) - 0.5}" height="5.6" fill="${i % 2 ? '#4a2a22' : '#5f3529'}"/>${naam ? (X(b) - X(a) > naam.length * 1.75 + 1 ? text((X(a) + X(b)) / 2, 62.4, naam, { a: 'middle', f: '#ece1c8', s: 3.2 }) : `<path d="M${(X(a) + X(b)) / 2} 64V${66 + (i % 2) * 4}" stroke="#7d6a58" stroke-width="0.25"/>${text((X(a) + X(b)) / 2 - (i ? 2 : 0), 69.2 + (i % 2) * 4, naam, { a: i ? 'middle' : 'start', s: 3.2 })}`) : ''}`).join('')}
        ${g.noten.map(([m, v, t]) => text(X(m), Y(v), t, { a: 'middle', f: '#d8a858', s: 3.7 })).join('')}
        ${[10, 20, 30].map(m => text(X(m), 74, `${m} min`, { a: m === 30 ? 'end' : 'middle', s: 3 }) + `<path d="M${X(m)} 64.4V70.4" stroke="#5a4034" stroke-width="0.25"/>`).join('')}</svg>`;
}
function beeldtijd(s) {
    const X = ms => 27 + ms / 44 * 100, h = 13;
    return `<svg viewBox="0 0 129 64">${text(0, 4, 'Hoe lang duurt één beeld? In milliseconden', { s: 4, f: '#ece1c8' })}
        ${[[s.doel, '120 fps'], [16.7, '60 fps'], [33.3, '30 fps']].map(([ms, t], i) => `<path d="M${X(ms)} 15V56" stroke="${i ? '#5a4034' : '#d8a858'}" stroke-width="${i ? 0.25 : 0.6}"/>${text(X(ms), 12.6, t, { a: 'middle', s: 3.5, f: i ? '#b8a88c' : '#d8a858' })}${text(X(ms), 60.5, nl(ms), { a: 'middle', s: 3.2 })}`).join('')}
        ${s.plekken.map((p, i) => { const y = 21 + i * h; return `${text(0, y + 1.3, p.naam, { s: 3.8, f: '#ece1c8' })}<path d="M${X(p.ms[0])} ${y}H${X(p.ms[1])}" stroke="#a83a35" stroke-width="3.2" stroke-linecap="round"/><circle cx="${X(p.midden)}" cy="${y}" r="2.1" fill="#ece1c8" stroke="#130b0a" stroke-width="0.6"/>${text(X(p.ms[1]) + 3, y + 1.3, '', {})}`; }).join('')}</svg>`;
}
function staven(title, list, unit, max, w = 129) {
    return `<svg viewBox="0 0 ${w} ${10 + list.length * 12.5}">${text(0, 4, title, { s: 4, f: '#ece1c8' })}${list.map(([naam, v], i) => {
        const y = 10 + i * 12.5, b = v / max * (w - 24);
        return `${text(0, y + 2.6, naam, { s: 3.6 })}<path d="M0 ${y + 4.4}H${b - 1}q1 0 1 1v2.2q0 1 -1 1H0Z" fill="#a83a35"/>${text(b + 2, y + 7.8, unit(v), { s: 3.8, f: '#ece1c8' })}`;
    }).join('')}</svg>`;
}

// ---- Sheets
const maak = {
    tijdlijn: b => { const X = u => 62 + (u - 11) / 6.5 * 208, h = 13.4; return `${kop(b)}<svg viewBox="0 0 273 ${14 + b.rijen.length * h}" style="display:block;width:273mm">${[11, 12, 13, 14, 15, 16, 17].map(u => `<path d="M${X(u)} 7V${12 + b.rijen.length * h}" stroke="#5a4034" stroke-width="0.25"/>${text(X(u), 4.5, u + ' uur', { a: 'middle', s: 3.6 })}`).join('')}${b.rijen.map(([naam, onder, van, tot, laat, soort], i) => { const y = 11 + i * h; return `${text(0, y + 4, naam, { s: 4.6, f: '#ece1c8' })}${text(0, y + 8.6, onder, { s: 3.2 })}<rect x="${X(van)}" y="${y}" width="${X(laat) - X(van)}" height="7.6" rx="1" fill="#8c1c22" fill-opacity="0.35"/><rect x="${X(van)}" y="${y}" width="${X(tot) - X(van)}" height="7.6" rx="1" fill="${soort === 'klaar' ? '#ece1c8' : '#a83a35'}"/>`; }).join('')}</svg><div class="legenda"><span><i style="background:#ece1c8"></i>klaar of bijna klaar</span><span><i style="background:#a83a35"></i>als het meezit</span><span><i style="background:#8c1c2259"></i>als er iets tegenzit</span></div>${voet(b)}`; },
    omslag: b => `${img(b.foto, '50% 30%')}<div><h1>${esc(b.titel)}</h1><p>${esc(b.onder)}</p><small>${esc(b.klein)}</small></div>`,
    antwoord: b => `${kop(b)}<p class="groot">${esc(b.groot)}</p><div class="blokken">${b.blokken.map(q => `<div><h2>${esc(q.t)}</h2><p>${esc(q.p)}</p></div>`).join('')}</div><p class="slot">${esc(b.slot)}</p>`,
    leeswijzer: b => `${kop(b)}<div class="vak"><div><p class="eerlijk">${esc(b.eerlijk)}</p><div class="sleutel">${[3, 2, 1].map(n => `${kaarsen(n)}<span>${Erg[n]}</span>`).join('')}</div><div class="sleutel" style="grid-template-columns:1fr;margin-top:5mm">${stand('klaar')}${stand('nu')}${stand('voorstel')}</div></div>
        <div><h2>${esc(b.tabelTitel)}</h2><table class="tab">${b.rijen.map(([a, s, c]) => `<tr><td style="width:68mm">${esc(a)}</td><td>${esc(c)}</td><td style="width:32mm;padding-right:0">${stand(s)}</td></tr>`).join('')}</table></div></div>`,
    vol: b => `${img(b.foto, b.positie)}<div class="schaduw"></div><div class="tekst"><div>${kop(b)}<p>${esc(b.tekst)}</p></div><p class="regel">${esc(b.regel)}</p></div>`,
    vier: b => `${kop(b)}<div class="vak">${b.fotos.map(f => `<div><div class="foto">${img(f.f, '50% 100%')}</div><h3>${esc(f.t)}</h3><p>${esc(f.p)}</p></div>`).join('')}</div>${voet(b)}`,
    zij: b => `${kop(b)}<div class="vak"><div>${b.fotos.map((f, i) => ({ f, html: `<div><div class="foto ${i ? '' : 'grootfoto'}${f.breed ? ' breed' : ''}">${img(f.f)}${merken(b.punten, i)}</div><p class="onder">${esc(f.b)}</p></div>` })).reduce((s, q, i) => s + (i === 1 ? '<div class="klein">' : '') + q.html, '')}</div></div><div class="punten">${punten(b.punten)}</div></div>`,
    voorna: b => `${kop(b)}<div class="paar">${b.fotos.map((f, i) => `<div><div class="foto">${img(f)}</div><p class="onder">${esc(b.labels[i])}</p></div>`).join('')}</div><div class="drie">${punten(b.punten)}</div>${voet(b)}`,
    briefjes: b => `${kop(b)}<div class="vak"><div class="links">${b.links.map(q => `<div><h2>${esc(q.t)}</h2><p>${esc(q.p)}</p></div>`).join('')}</div><div><div class="plaats"><div class="brief een"><i>For you only</i>${esc(b.een)}</div><div class="brief twee"><i>For you only</i>${esc(b.twee)}</div></div><p class="onder">${esc(b.bijschrift)}</p><h2 style="margin-top:7mm">${esc(b.regelsTitel)}</h2><ul>${b.regels.map(r => `<li>${esc(r)}</li>`).join('')}</ul></div></div>`,
    curves: b => `${kop(b)}${b.grafieken.map(g => curve(g, b.max)).join('')}${voet(b)}`,
    stappen: b => `${kop(b)}<p class="kern">${esc(b.kern)}</p><ol>${b.stappen.map(s => `<li><span>${s.u}</span><h3>${esc(s.t)}</h3><p>${esc(s.p)}</p><em>${esc(s.g)}</em></li>`).join('')}</ol>${voet(b)}`,
    tweede: b => `<div class="foto">${img(b.foto, '0% 50%')}</div><div class="rechts">${kop(b)}${b.punten.map(p => `<div><h2>${esc(p.t)}</h2><p>${esc(p.p)}</p>${stand(p.s)}</div>`).join('')}</div>`,
    lessen: b => `${kop(b)}<div class="vak">${b.lessen.map(l => `<div class="les"><h2>${esc(l.t)}</h2><div class="spel">${esc(l.spel)}</div><dl><dt>Feit</dt><dd>${esc(l.feit)}</dd><dt>Dus</dt><dd class="ons">${esc(l.les)}</dd></dl></div>`).join('')}</div>${voet(b)}`,
    lijst: b => `${kop(b)}<table class="tab"><tr><th></th><th>Wat</th><th>Hoeveel werk</th><th>Risico</th><th>Stand</th></tr>${b.rijen.map(([t, e, g, s], i) => `<tr><td>${b.van + i}</td><td>${esc(t)}</td><td>${maat(e)}</td><td>${maat(g)}</td><td>${stand(s)}</td></tr>`).join('')}</table>${voet(b)}`,
    snelheid: b => { const s = j.snelheid; return `${kop(b)}<div class="vak"><div>${beeldtijd(s)}<p class="onder">De balk is wat gemeten werd, het bolletje het gewone. Alles moet links van de gele lijn.</p></div><div>${staven('Wat win je in de grote hal als je iets uitzet?', s.winst, v => `${nl(v)} ms`, 13)}<p class="onder">Deze winsten overlappen. Je mag ze niet optellen.</p></div></div>
        <div class="uitleg">${s.uitleg.map(u => `<div><h3>${esc(u.t)}</h3><p>${esc(u.p)}</p></div>`).join('')}</div><table class="tab" style="margin-top:7mm"><tr><th>Plek</th><th>Voor de verbeteringen</th><th>Versie ${j.versieNa}</th><th>Doel</th></tr>${s.plekken.map(p => `<tr><td>${esc(p.naam)}</td><td>${p.fps}&nbsp;fps</td><td>${p.na === null ? 'nog te meten' : `${nl(p.na)}&nbsp;fps`}</td><td>120&nbsp;fps</td></tr>`).join('')}</table>${voet(s)}`; },
    driehoeken: b => { const d = j.driehoeken; return `${kop(b)}<div class="vak"><div><p class="zin">${esc(d.antwoord)}</p><div class="cijfers">${d.totaal.map(([a, c]) => `<div><b>${c}</b>miljoen, ${esc(a.toLowerCase())}</div>`).join('')}</div><div style="margin-top:9mm">${staven('Waar je ze niet verwacht, in duizenden driehoeken', d.dingen, v => `${v}.000`, 334)}</div></div><div class="doen"><h2 style="margin-bottom:3mm">Wat eraan gebeurt</h2>${d.doen.map(q => `<div><h3>${esc(q.t)}</h3><p>${esc(q.p)}</p>${stand(q.s)}</div>`).join('')}</div></div>${voet(d)}`; },
    vragen: b => `${kop(b)}<div class="vak">${b.vragen.map((q, i) => `<div class="vraag"><b>${i + 1}</b><div><h3>${esc(q.v)}</h3><p>${esc(q.a)}</p></div></div>`).join('')}</div>`,
    spoiler: b => `<h1>${esc(b.titel)}</h1><p>${esc(b.tekst)}</p><p>${esc(b.naar)}</p>`,
    host: b => `${kop(b)}<div class="paar">${b.fotos.map((f, i) => `<div><div class="foto">${img(f)}${b.ring[0] === i ? `<div class="ring" style="left:${b.ring[1]}%;top:${b.ring[2]}%"></div>` : ""}</div><p class="onder">${esc(b.bij[i])}</p></div>`).join('')}</div><div class="vijf">${b.punten.map(p => `<div><h3>${esc(p.t)}</h3><p>${esc(p.p)}</p></div>`).join('')}</div>`,
    bronnen: b => `${kop(b)}<div class="stroom">${b.lijst.map(q => `<div>${esc(q.titel)}<br><a href="${esc(q.url)}">${esc(new URL(q.url).hostname.replace('www.', ''))}</a>${q.gelezen === 'pagina' ? '' : ` <span>(${esc(q.gelezen)})</span>`}</div>`).join('')}</div>${voet(b)}`,
    na: b => `${kop(b)}<div class="paar"><div><div class="foto">${img(b.voor)}</div><p class="onder">Voor</p></div><div><div class="foto"><img src="${pathToFileURL(b.na).href}"></div><p class="onder">Versie ${j.versieNa}</p></div></div><p class="zin">${esc(b.tekst)}</p>`,
};
const klas = { voorna: 'voorna', na: 'voorna nablad', host: 'hostblad', antwoord: 'antwoord papier', vragen: 'vragen papier' };

const bladen = j.bladen.flatMap(b => {
    if (b.soort === 'bronnen') {
        const half = Math.ceil(j.bronnen.length / 2);
        return [{ ...b, lijst: j.bronnen.slice(0, half) }, { ...b, titel: 'Bronnen, vervolg', lijst: j.bronnen.slice(half), voet: 'Zonder vermelding is de pagina gelezen. Meningen van spelers zijn meningen, geen cijfers.' }];
    }
    const na = b.na && naFoto(b.na.foto);
    return na ? [b, { soort: 'na', deel: b.deel, titel: `Voor en na: ${b.titel[0].toLowerCase()}${b.titel.slice(1)}`, voor: b.na.voor, na, tekst: b.na.tekst }] : [b];
});
const zonder = ['omslag', 'spoiler'];
const html = `<!DOCTYPE html><html lang="nl"><head><meta charset="utf-8"><title>${esc(j.naam)}</title><link rel="stylesheet" href="${pathToFileURL(path.join(here, 'stijl.css')).href}"></head><body>${bladen.map((b, i) => `<section class="${klas[b.soort] ?? b.soort}${b.heel ? ' heel' : ''}${b.deel === 'Spoiler' ? ' geheim' : ''}">${maak[b.soort](b)}${zonder.includes(b.soort) ? '' : `<footer><span>${b.deel === 'Spoiler' ? 'Spoiler' : `Deel ${b.deel}, ${esc(j.delen[b.deel])}`}</span><span>${i + 1}</span></footer>`}</section>`).join('')}</body></html>`;

// Runs in the page: whatever sticks out of its sheet, runs into the foot of it or is cut off.
const nakijken = () => {
    const wrong = [];
    document.querySelectorAll('section').forEach((s, i) => {
        const r = s.getBoundingClientRect(), voet = s.querySelector('.voet') ?? s.querySelector('footer'), low = voet && !s.matches('.vol, .tweede') ? voet.getBoundingClientRect().top : r.bottom;
        for (const e of s.querySelectorAll('h1, h2, h3, p, td, li, dd, small, .stand, .onderaan, .onder, .foto, svg text, .bronnen .stroom div')) {
            if (e.closest('.voet, footer')) continue;
            if (e.matches('.tweede .foto')) continue;
            const q = e.getBoundingClientRect();
            if (q.width && (q.right > r.right - 10 || q.left < r.left - 1 || q.bottom > low - 1)) wrong.push(`blad ${i + 1}: buiten het blad: ${(e.textContent || e.className).slice(0, 50)} (${Math.round(q.bottom - low)} px)`);
        }
        for (const e of s.querySelectorAll('.les, .vraag, .stappen li, .brief')) if (e.scrollHeight > e.clientHeight + 2) wrong.push(`blad ${i + 1}: past niet: ${e.textContent.slice(0, 40)} (${e.scrollHeight - e.clientHeight} px)`);
        const words = [...s.querySelectorAll('svg text')].filter(t => t.textContent).map(t => [t.textContent, t.getBoundingClientRect()]);
        words.forEach(([a, p], x) => words.slice(x + 1).forEach(([b, q]) => { if (p.left < q.right && q.left < p.right && p.top + 2 < q.bottom && q.top + 2 < p.bottom) wrong.push(`blad ${i + 1}: over elkaar: ${a} / ${b}`); }));
    });
    return { wrong, count: document.querySelectorAll('section').length };
};

const browser = ['C:/Program Files/Google/Chrome/Application/chrome.exe', 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'].find(f => fs.existsSync(f));
if (!browser) throw new Error('Chrome of Edge is nodig.');
const work = fs.mkdtempSync(path.join(os.tmpdir(), 'verbeterplan-')), sheet = path.join(work, 'blad.html');
fs.writeFileSync(sheet, html);
const chrome = spawn(browser, ['--headless=new', '--disable-gpu', '--no-first-run', '--allow-file-access-from-files', '--remote-debugging-port=0', `--user-data-dir=${path.join(work, 'profile')}`, 'about:blank'], { stdio: ['ignore', 'ignore', 'pipe'] });
let ws, id = 0;
const waiting = new Map(), rest = ms => new Promise(r => setTimeout(r, ms));
const ask = (method, params = {}) => new Promise((ok, no) => { waiting.set(++id, [ok, no]); ws.send(JSON.stringify({ id, method, params })); });
const run = async expression => {
    const r = await ask('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true });
    if (r.exceptionDetails) throw new Error(r.exceptionDetails.exception?.description ?? r.exceptionDetails.text);
    return r.result.value;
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
    await ask('Page.navigate', { url: pathToFileURL(sheet).href });
    for (let i = 0; !await run(`document.readyState === 'complete' && document.title === ${JSON.stringify(j.naam)}`); i++) { if (i > 300) throw new Error('Het blad laadt niet.'); await rest(50); }
    const fonts = await run(`document.fonts.ready.then(() => [...document.fonts].map(f => f.family + ' ' + f.status).join(', '))`);
    const { wrong, count } = await run(`(${nakijken})()`), { data } = await ask('Page.printToPDF', { printBackground: true, preferCSSPageSize: true });
    fs.writeFileSync(path.join(here, `${j.naam}.pdf`), Buffer.from(data, 'base64'));
    console.log(`${j.naam}.pdf: ${count} bladen, ${(data.length * 0.75 / 1e6).toFixed(1)} MB, letters: ${fonts}${wrong.map(w => '\n    ' + w).join('')}`);
} finally {
    ws?.close();
    if (chrome.exitCode === null) { const gone = new Promise(r => chrome.once('exit', r)); chrome.kill(); await gone; }
    fs.rmSync(work, { recursive: true, force: true, maxRetries: 20, retryDelay: 200 });
}
