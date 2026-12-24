// The parts of a model and how large they are: node size.mjs <model> ...
import * as W from '../../../../AgentScripts/trailer/world.mjs';
for (const name of process.argv.slice(2)) for (const root of W.load(`Assets/Models/${name}.prefab`)) for (const n of W.all(root)) {
    if (!n.mesh || !n.shown) continue;
    const mesh = W.meshOf(n.mesh), m = W.matrixOf(n), a = [9e9, 9e9, 9e9], b = [-9e9, -9e9, -9e9];
    for (let i = 0; i < mesh.place.length; i += 3) W.point(m, [...mesh.place.slice(i, i + 3)]).forEach((v, k) => { a[k] = Math.min(a[k], v); b[k] = Math.max(b[k], v); });
    if (n.name !== 'Shadow') console.log(name, '/', n.name, a.map((v, k) => `${v.toFixed(2)}..${b[k].toFixed(2)}`).join('  '));
}
