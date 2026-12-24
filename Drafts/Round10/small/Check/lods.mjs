// How many triangles a model has, from near to far: node lods.mjs <model> ...
import fs from 'fs';
for (const n of process.argv.slice(2)) {
    const t = fs.readFileSync(`Assets/Models/${n} meshes.asset`, 'latin1'), out = [];
    for (const m of t.split(/^--- /m).slice(1)) {
        const name = /m_Name: (.*)/.exec(m)?.[1], levels = [...m.matchAll(/m_IndexStart: (\d+)\s+m_IndexCount: (\d+)/g)].map(x => x[2] / 3), all = +/indexCount: (\d+)/.exec(m)?.[1] / 3;
        out.push(`${name} ${levels.length ? levels.join('>') : all}`);
    }
    console.log(n + ':', out.join(', '));
}
