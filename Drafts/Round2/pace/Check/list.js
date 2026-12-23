// The same references and symbols as the project files of Unity, but the drafts instead of the originals.
const fs = require('fs'), path = require('path');
const [root, out, ...drafts] = process.argv.slice(2);
fs.mkdirSync(out, { recursive: true });
const walk = dir => fs.existsSync(dir) ? fs.readdirSync(dir, { withFileTypes: true }).flatMap(f => f.isDirectory() ? walk(path.join(dir, f.name)) : [path.join(dir, f.name)]) : [];
for (const [name, folder] of [['Assembly-CSharp', 'Assets/Scripts'], ['Assembly-CSharp-Editor', 'Assets/Editor']]) {
    const dll = `${out}/${name}.dll`;
    if (fs.existsSync(dll)) fs.unlinkSync(dll);
    const project = fs.readFileSync(`${root}/${name}.csproj`, 'utf8');
    const files = new Map();
    for (const base of [root, ...drafts.map(d => `${root}/Drafts/Round2/${d}`)])
        for (const file of walk(`${base}/${folder}`)) if (file.endsWith('.cs')) files.set(path.relative(base, file), file);
    const hints = [...project.matchAll(/<HintPath>(.*?)<\/HintPath>/g)].map(m => path.isAbsolute(m[1]) ? m[1] : `${root}/${m[1]}`).filter(p => !/[\\/]Assembly-CSharp(-Editor)?\.dll$/.test(p));
    const references = project.matchAll(/<ProjectReference Include="(.*?)\.csproj"/g);
    for (const r of references) hints.push(r[1] === 'Assembly-CSharp' ? `${out}/Assembly-CSharp.dll` : `${root}/Library/ScriptAssemblies/${r[1]}.dll`);
    const symbols = project.match(/<DefineConstants>(.*?)<\/DefineConstants>/)[1];
    fs.writeFileSync(`${out}/${name}.rsp`, ['-target:library', '-nostdlib+', '-langversion:9.0', '-unsafe', '-nowarn:0169,0649,1701,1702', `-define:${symbols}`, `-out:"${dll}"`, ...[...new Set(hints)].map(h => `-r:"${h}"`), ...[...files.values()].map(f => `"${f}"`)].join('\n'));
}
