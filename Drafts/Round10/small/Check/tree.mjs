// What stands in a room: node tree.mjs <room> [group]
import * as W from '../../../../AgentScripts/trailer/world.mjs';
const roots = W.load('Assets/Scenes/Castle.unity'), [name, group = 'Things'] = process.argv.slice(2), r = roots.find(x => x.name === name), f = v => v.map(x => x.toFixed(2)).join(' ');
const from = group === '.' ? r : r.kids.find(k => k.name === group), count = new Map();
for (const k of from.kids) { const n = count.get(k.name) ?? 0; count.set(k.name, n + 1); if (n < 3) console.log(k.name, '|', f(k.t), '| yaw', (2 * Math.atan2(k.r[1], k.r[3]) * 180 / Math.PI).toFixed(0), k.mesh ? '*' : '', '|', k.kids.map(c => `${c.name}${c.mesh ? '*' : ''} ${f(c.t)}`).join('; ').slice(0, 260)); }
