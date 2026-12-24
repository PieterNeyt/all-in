// Maakt "All In het boek.pdf" uit inhoud-*.json (lijsten van bladen met "soort"). Nog niet gedraaid: de inhoud ontbreekt.
import fs from 'fs';
import path from 'path';
import { fileURLToPath, pathToFileURL } from 'url';
import { open } from './browser.mjs';

const here = path.dirname(fileURLToPath(import.meta.url)), Naam = 'All In het boek';
const bladen = fs.readdirSync(here).filter(f => /^inhoud-.*\.json$/.test(f)).sort().flatMap(f => JSON.parse(fs.readFileSync(path.join(here, f), 'utf8')));
if (!bladen.length) throw new Error('Er is nog geen inhoud-*.json. Zie STATE.md.');
const esc = t => String(t).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
const lap = t => [t].flat().map(p => `<p>${esc(p)}</p>`).join('');
const img = naam => { const f = path.join(here, 'beelden', `${naam}.jpg`); if (!fs.existsSync(f)) throw new Error(`Beeld ontbreekt: ${naam}`); return `<img src="${pathToFileURL(f).href}">`; };
const maak = {
    vol: b => `${img(b.foto)}<div class="tekst"><h1>${esc(b.titel)}</h1>${lap(b.tekst)}</div>`,
    toen: b => `<h1>${esc(b.titel)}</h1><div class="vak"><div>${b.prompts.map(p => `<div class="q"><i>${esc(p.u)}</i>${esc(p.q)}</div>`).join('')}</div><div><div class="foto">${img(b.foto)}</div>${lap(b.werd)}</div></div>`,
    scene: b => `<div class="foto">${img(b.foto)}</div><div class="vak">${b.punten.map(p => `<div><h2>${esc(p.t)}</h2>${lap(p.p)}</div>`).join('')}</div>`,
    spoiler: b => `<h1>${esc(b.titel)}</h1>${lap(b.tekst)}`,
    prompts: b => `<h1>${esc(b.titel)}</h1><div class="kolommen">${b.items.map(p => `<p><b>${esc(p.u)}</b> ${esc(p.q)}</p>`).join('')}</div>`,
};
let geheim = false;
const vellen = bladen.map((b, i) => { if (b.soort === 'spoiler') geheim = true; return `<section class="${b.soort}${geheim ? ' geheim' : ''}">${maak[b.soort](b)}<footer><span>${geheim ? 'Spoiler' : ''}</span><span>${i + 1}</span></footer></section>`; });
const html = path.join(here, 'boek.html');
fs.writeFileSync(html, `<!DOCTYPE html><html lang="nl"><head><meta charset="utf-8"><title>${Naam}</title><link rel="stylesheet" href="stijl.css"></head><body>${vellen.join('')}</body></html>`);
const nakijken = () => [...document.querySelectorAll('section')].flatMap((s, i) => { const r = s.getBoundingClientRect(), laag = s.querySelector('footer').getBoundingClientRect().top; return [...s.querySelectorAll('h1, h2, p, .q, svg text')].filter(e => { const k = e.getBoundingClientRect(); return k.right > r.right - 10 || k.bottom > laag; }).map(e => `blad ${i + 1} steekt uit: ${e.textContent.slice(0, 50)}`); });
await open(async ({ ask, run, go }) => {
    await go(pathToFileURL(html).href);
    const fout = await run(`(${nakijken})()`), { data } = await ask('Page.printToPDF', { printBackground: true, preferCSSPageSize: true });
    fs.writeFileSync(path.join(here, `${Naam}.pdf`), Buffer.from(data, 'base64'));
    console.log(`${bladen.length} bladen, ${(data.length * 0.75 / 1e6).toFixed(1)} MB`, fout.join('\n'));
});
