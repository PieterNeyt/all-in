// Writes the three projects: the game, the editor, and the test of keys, pages and rules.
const fs = require('fs'), path = require('path');
const here = process.env.HERE, out = process.env.OUT, mine = path.join(here, '..'), root = path.join(here, '../../../..');
const list = (dir, end) => fs.readdirSync(dir, { withFileTypes: true }).flatMap(f => f.isDirectory() ? list(path.join(dir, f.name), end) : f.name.endsWith(end) ? [path.join(dir, f.name)] : []);
const write = (file, words) => { fs.mkdirSync(path.dirname(file), { recursive: true }); fs.writeFileSync(file, words); };

// The lines of NEEDS.md, carried out on copies.
const needs = fs.readFileSync(path.join(mine, 'NEEDS.md'), 'utf8').replace(/\r\n/g, '\n');
const changed = {};
for (const part of needs.split('\n## ').slice(1)) {
    const file = part.match(/^Assets\S+\.cs/);
    if (!file) continue;
    let text = fs.readFileSync(path.join(root, file[0]), 'utf8').replace(/\r\n/g, '\n');
    for (const [, old, line, block] of part.matchAll(/Old: `(.+)`\nNew:(?: `(.+)`|\n```\n([\s\S]+?)\n```)/g)) {
        if (text.split(old).length !== 2) throw new Error(`${file[0]} has not once: ${old}`);
        text = text.split(old).join(line ?? block);
    }
    changed[file[0]] = path.join(out, 'Changed', path.basename(file[0]));
    write(changed[file[0]], text);
}
const own = Object.fromEntries(list(path.join(mine, 'Assets'), '.cs').map(f => [path.relative(mine, f).replace(/\\/g, '/'), f]));
const all = { ...Object.fromEntries(list(path.join(root, 'Assets'), '.cs').map(f => [path.relative(root, f).replace(/\\/g, '/'), f])), ...changed, ...own };

function project(name, from, files, more) {
    let text = fs.readFileSync(path.join(root, from), 'utf8').replace(/^\uFEFF/, '').replace(/\r\n/g, '\n');
    text = text.replace(/<HintPath>(?![A-Za-z]:)/g, `<HintPath>${root}/`).replace(/\s*<(Compile|None|Analyzer) Include="[^"]*"[^>]*\/>/g, '').replace(/<ProjectReference[\s\S]*?(<\/ProjectReference>|\/>)/g, '');
    text = text.replace(/<OutputPath>.*?<\/OutputPath>/, `<OutputPath>${out}/${name}/bin/</OutputPath>`).replace(/<BaseIntermediateOutputPath>.*?<\/BaseIntermediateOutputPath>/, `<BaseIntermediateOutputPath>${out}/${name}/obj/</BaseIntermediateOutputPath>`);
    text = text.replace(/<\/Project>\s*$/, `<ItemGroup>${more}${files.map(f => `<Compile Include="${f}" />`).join('\n')}</ItemGroup></Project>`);
    write(`${out}/${name}/${name}.csproj`, text);
}
const names = Object.keys(all), isEditor = n => n.includes('/Editor/');
project('Game', 'Assembly-CSharp.csproj', names.filter(n => !isEditor(n)).map(n => all[n]), '');
project('Editor', 'Assembly-CSharp-Editor.csproj', names.filter(isEditor).map(n => all[n]), `<Reference Include="Assembly-CSharp"><HintPath>${out}/Game/bin/Assembly-CSharp.dll</HintPath></Reference>`);

const sim = path.join(root, 'Drafts/Play/Comfort/Sim'), scripts = path.join(root, 'Assets/Scripts');
const uses = [path.join(sim, 'ComfortSim.cs'), `${out}/Stand.cs`, path.join(here, 'FocusSim.cs'), own['Assets/Scripts/Keys.cs'], own['Assets/Scripts/HowPages.cs'], own['Assets/Scripts/FocusRules.cs'], ...['Ink', 'PointRules', 'Chapters', 'Carried'].map(n => path.join(scripts, n + '.cs'))];
// The keyboard of the other test, with the new keys on it.
write(`${out}/Stand.cs`, fs.readFileSync(path.join(sim, 'Stand.cs'), 'utf8').replace('escape f1 enter', '1 2 3 escape f1 enter').replace('string shown = isAzerty', 'string shown = isAzerty && key == "1" ? "&" : isAzerty').replace('rightStickPress dpad', 'rightStickPress leftStickPress dpad'));
write(`${out}/Sim/Sim.csproj`, `<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><LangVersion>9.0</LangVersion><StartupObject>FocusSim</StartupObject><AppendTargetFrameworkToOutputPath>false</AppendTargetFrameworkToOutputPath><OutputPath>bin/</OutputPath><EnableDefaultCompileItems>false</EnableDefaultCompileItems><NoWarn>CS0649;CS8632;CS0436</NoWarn></PropertyGroup><ItemGroup>${uses.map(f => `<Compile Include="${f}" />`).join('')}<Reference Include="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/Managed/UnityEngine/UnityEngine*Module.dll" /></ItemGroup></Project>`);
