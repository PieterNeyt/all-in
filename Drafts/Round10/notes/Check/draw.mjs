// Draws the small paper and the last page with the numbers of NoteSheet.cs and NotePage.cs, and tries whether every text fits with the fonts of the game.
// Imitated in a browser: Unity breaks lines nearly the same, not exactly. Run: node Check/draw.mjs
import { readFileSync, writeFileSync, mkdtempSync } from 'fs';
import { execFileSync } from 'child_process';
import { tmpdir } from 'os';
import { dirname, join } from 'path';
import { fileURLToPath, pathToFileURL } from 'url';

const here = dirname(fileURLToPath(import.meta.url)), root = join(here, '../../../..'), temp = mkdtempSync(join(tmpdir(), 'notes-'));
const code = readFileSync(join(here, '../Assets/Scripts/NotePairs.cs'), 'utf8');
const part = code.slice(code.indexOf('All ='));
const words = [...part.matchAll(/Words = "([^"]+)"/g)].map(m => m[1]);
const own = readFileSync(join(here, '../Assets/Scripts/PrivateNotes.cs'), 'utf8');
const answers = [...own.matchAll(/(?:Thanks|Pities) = \{ (.+) \};/g)].flatMap(m => [...m[1].matchAll(/"([^"]+)"/g)].map(a => a[1]));
const font = name => pathToFileURL(join(root, 'Assets/Resources/Fonts', name + '.ttf')).href;
const find = start => words.find(w => w.startsWith(start));

const css = `@font-face{font-family:T;src:url(${font('Title')})}@font-face{font-family:W;src:url(${font('Words')})}
body{margin:0;background:#000;font-family:W;color:#2a2226}div{position:absolute;box-sizing:border-box}
.t{display:flex;white-space:pre-line}.t span{width:100%}.cap{display:inline-block;background:#f5f0e6;border:1.5px solid #2a2226;border-bottom-width:4px;border-radius:0;color:#801c26;font-weight:bold;padding:0 6px;margin-right:6px}`;
const js = `
// Place from the middle, y up, as in Unity.
function box(on,x,y,w,h,c){const d=document.createElement('div');d.style.cssText='left:'+(on.offsetWidth/2+x-w/2)+'px;top:'+(on.offsetHeight/2-y-h/2)+'px;width:'+w+'px;height:'+h+'px;background:'+c;on.append(d);return d}
function text(on,words,size,x,y,w,h,side,c,least,family){const d=box(on,x,y,w,h,'none');d.className='t';d.style.color=c;d.style.alignItems=side=='up'?'flex-start':'center';const s=document.createElement('span');s.textContent=words;s.style.textAlign=side=='up'?'left':'center';if(family)s.style.fontFamily=family;d.append(s);
let n=size;for(;;n--){s.style.fontSize=n+'px';if(!least||n<=least||s.offsetHeight<=h&&s.scrollWidth<=w)break}
d.size=n;d.fits=s.offsetHeight<=h+1&&s.scrollWidth<=w+1;return d}
function key(on,line,y){const d=box(on,0,y,10,28,'#ece2cb');d.style.cssText+=';width:auto;white-space:nowrap;padding:3px 10px;font-size:13px;line-height:20px';d.innerHTML='<span class=cap>N</span>'+line;d.style.left=(on.offsetWidth-d.offsetWidth)/2+'px';d.wide=d.offsetWidth}
function stamp(on,name,x,y,n){const c=name=='DONE'?'#2a2226':'#801c26',w=name.length*n*0.74+n,h=n*1.55,d=box(on,x,y,w,h,'#ece2cb');d.style.border='2.5px solid '+c;d.style.transform='rotate('+(name=='SHOWN'?-7:6)+'deg)';const t=text(d,name,n,-2.5,2.5,w,h,'mid',c);t.style.fontWeight='bold';t.style.whiteSpace='nowrap'}
function sheet(on,title,words,end,canShow,canPut){const W=252,H=196,left=12,up=78;const s=box(on,-on.offsetWidth/2+left+W/2,up,W,H,'#b09a74');box(s,0,0,W-4,H-4,'#ece2cb');text(s,title,14,0,H/2-18,W-20,20,'mid','#801c26');
const t=text(s,words,19,0,14,W-28,108,'mid','#2a2226',14);if(canShow)key(s,'hold: Show your friend',-H/2+47);if(canPut)key(s,'Put away',-H/2+19);if(end)stamp(s,end,44,-H/2+30,20);return t}
`;

function shoot(name, wide, body) {
    const page = join(temp, name + '.html');
    writeFileSync(page, `<meta charset=utf8><style>${css}#s{width:${wide}px;height:720px;overflow:hidden}</style><div id=s></div><pre id=o style="display:none"></pre><script>${js}
document.fonts.load('19px W').then(()=>document.fonts.load('19px T')).then(()=>{const s=document.getElementById('s');${body}})</script>`);
    const chrome = 'C:/Program Files/Google/Chrome/Application/chrome.exe', common = ['--headless=new', '--disable-gpu', '--allow-file-access-from-files', '--user-data-dir=' + join(temp, 'profile'), '--virtual-time-budget=4000', '--hide-scrollbars'];
    if (name !== "fits") execFileSync(chrome, [...common, `--window-size=${wide},720`, '--screenshot=' + join(here, '../Pictures', name + '.png'), pathToFileURL(page).href], { stdio: 'ignore' });
    return execFileSync(chrome, [...common, '--dump-dom', pathToFileURL(page).href], { stdio: ['ignore', 'pipe', 'ignore'] }).toString();
}

// Where the others write: HudRules, Guide and Stage.
const others = wide => `s.style.background='linear-gradient(#3a3340,#1d1a20)';
const o=(x,y,w,h,n)=>{const d=box(s,x,y,w,h,'rgba(255,255,255,.12)');d.style.cssText+=';color:#ddd;font-size:13px;text-align:center;padding-top:4px';d.textContent=n};
o(0,270,460,34,'news of the plan');o(0,66,420,32,'sign of a door');o(0,-90,520,60,'what you can do here');o(0,-318,${wide} - 300,60,'subtitles');o(${wide}/2-70,-300,120,70,'plan');`;
for (const [size, wide] of [['16x9', 1280], ['4x3', 960]]) {
    shoot('paper ' + size, wide, others(wide) + `sheet(s,'ONLY FOR YOU',${JSON.stringify(find('Look over your shoulder'))},'',true,false)`);
}
shoot('papers', 1280, `s.style.background='#2b2730';const go=(x,y,a)=>{const d=box(s,x,y,300,240,'none');const t=sheet(d,...a);t.parentNode.style.top='20px';};
go(-400,150,['ONLY FOR YOU','Your friend did not get one.\\n'+${JSON.stringify(find('Give the chain'))},'',true,true]);
go(0,150,['UNDER YOUR PLATE, ONLY FOR YOU',${JSON.stringify(find('Do not look at me'))},'',true,true]);
go(400,150,['YOUR FRIEND SHOWS YOU THIS',${JSON.stringify(find('Get behind'))},'',false,false]);
go(-400,-150,['ONLY FOR YOU',${JSON.stringify(answers[0])},'DONE',false,false]);
go(0,-150,['ONLY FOR YOU',${JSON.stringify(answers[4])},'REFUSED',false,false]);
go(400,-150,['ONLY FOR YOU','Not any more. Your friend reads it now.','SHOWN',false,false]);`);

const rows = [['Look at your friend for five', 'Look at your friend for five', 'DONE', 'DONE'], ['Tug the chain three', 'Something may tug', 'DONE', 'REFUSED'], ['Turn your back on', 'Make your friend look', 'SHOWN', 'DONE'], ['Do not touch your plate', 'Eat everything', 'DONE', 'DONE'], ['Stand up. Say', 'Do not leave your chair', 'REFUSED', 'DONE']];
const last = count => `text(s,'WHAT YOU DID NOT TELL EACH OTHER',38,0,306,940,56,'mid','#ece2cb',0,'T');text(s,'THE BIG ONE, YOU',20,-226,248,436,28,'mid','#b09a74');text(s,'THE NERD',20,226,248,436,28,'mid','#b09a74');
const rows=${JSON.stringify(rows.slice(0, count).map(r => [find(r[0]), find(r[1]), r[2], r[3]]))};
rows.forEach((r,n)=>{for(let i=0;i<2;i++){const x=i?226:-226,y=178-104*n;box(s,x,y,436,92,'#b09a74');box(s,x,y,432,88,'#ece2cb');text(s,r[i],19,x,y+14,404,50,'up','#2a2226',14);stamp(s,r[2+i],x+146,y-22,18)}});
text(s,'One of you cannot keep a secret. I can.',24,0,-304,900,40,'mid','#ece2cb');`;
shoot('last page', 1280, last(4));
shoot('last page 4x3 with five', 960, last(5));

const all = words.map((w, i) => i < 4 ? 'Your friend did not get one.\n' + w : w).concat(answers, 'Not any more. Your friend reads it now.');
const dom = shoot('fits', 0, `s.style.width='1280px';let least=99,bad=[],cell=99,wide=0;
for(const w of ${JSON.stringify(all)}){const t=sheet(s,'UNDER YOUR PLATE, ONLY FOR YOU',w,'',true,true);least=Math.min(least,t.size);if(!t.fits)bad.push(w);const h=t.parentNode.children[1];if(!h.fits)bad.push('title');wide=Math.max(wide,...[...t.parentNode.children].map(c=>c.wide||0));const c=text(s,w,19,0,0,404,50,'up','#000',14);cell=Math.min(cell,c.size);if(!c.fits)bad.push('page: '+w)}
document.getElementById('o').textContent='RESULT ${all.length} texts, smallest on the paper '+least+', on the last page '+cell+', widest key line '+wide+' of 248, do not fit: '+(bad.join(' | ')||'none');`);
console.log(dom.match(/RESULT [^<]*(?=<\/pre>)/)[0]);
