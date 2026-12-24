import { load } from './tree.mjs';
for (const n of ['Hunt', 'Cellar', 'Below', 'Escape']) console.log(n, load('Scenes/' + n + '.unity').lamps.filter(l => l.shadow).map(l => l.path + ' t' + l.type + (l.active ? '' : ' off')).join('; '));
