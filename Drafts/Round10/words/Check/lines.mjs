// The lines until the dinner is over, for screens.html. node lines.mjs <Resources> <out>
import fs from 'fs';
const [,,from,to]=process.argv, read=f=>JSON.parse(fs.readFileSync(`${from}/${f}`,'utf8')).lines, out=[];
for(const e of [...read('lines.json'),...read('Parts/castle.json'),...read('Parts/dinner.json')]) if(!e.id.startsWith('menu.')) for(const t of [e.text,...e.variants]) out.push([e.speaker.toUpperCase(),t]);
fs.writeFileSync(to,'var until='+JSON.stringify(out));
