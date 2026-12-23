import fs from 'fs';
import path from 'path';
// The references of the projects that Unity made, the files of today.
const [root, mine, out] = process.argv.slice(2).map(p => path.resolve(p));
const walk = d => fs.existsSync(d) ? fs.readdirSync(d, { withFileTypes: true }).flatMap(e => e.isDirectory() ? walk(path.join(d, e.name)) : e.name.endsWith('.cs') ? [path.join(d, e.name)] : []) : [];
const isEditor = f => /[\\/]Editor[\\/]/.test(f);
const drafts = walk(path.join(mine, 'Assets')).map(f => path.relative(mine, f));
const names = new Set(drafts);
const all = walk(path.join(root, 'Assets')).map(f => path.relative(root, f)).filter(f => !names.has(f)).map(f => path.join(root, f)).concat(drafts.map(f => path.join(mine, f)));
function project(name, from, files, extra) {
    const old = fs.readFileSync(path.join(root, from), 'utf8');
    const refs = [...old.matchAll(/<Reference Include="([^"]+)">\s*<HintPath>([^<]+)<\/HintPath>/g)].filter(r => !r[1].startsWith('Assembly-CSharp')).map(r => `<Reference Include="${r[1]}"><HintPath>${path.resolve(root, r[2])}</HintPath><Private>false</Private></Reference>`);
    const defines = old.match(/<DefineConstants>([^<]+)</)[1];
    for (const m of old.matchAll(/<ProjectReference Include="([^"]+)\.csproj"/g)) if (!m[1].startsWith('Assembly-CSharp')) refs.push(`<Reference Include="${m[1]}"><HintPath>${path.join(root, 'Library/ScriptAssemblies', m[1] + '.dll')}</HintPath><Private>false</Private></Reference>`);
    fs.mkdirSync(path.join(out, name.toLowerCase()), { recursive: true });
    fs.writeFileSync(path.join(out, name.toLowerCase(), name + '.csproj'), `<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>netstandard2.1</TargetFramework><LangVersion>9.0</LangVersion><EnableDefaultItems>false</EnableDefaultItems><AllowUnsafeBlocks>true</AllowUnsafeBlocks><NoWarn>CS0649;CS8632;CS0169;CS0414;CS1701;CS1702;CS0436;MSB3277</NoWarn><DefineConstants>${defines}</DefineConstants><NoStdLib>true</NoStdLib><DisableImplicitFrameworkReferences>true</DisableImplicitFrameworkReferences><GenerateAssemblyInfo>false</GenerateAssemblyInfo><GenerateTargetFrameworkAttribute>false</GenerateTargetFrameworkAttribute></PropertyGroup><ItemGroup>${files.map(f => `<Compile Include="${f}" />`).join('')}${refs.join('')}${extra}</ItemGroup></Project>`);
    console.log(`${name}: ${files.length} files, ${refs.length} references`);
}
project('Game', 'Assembly-CSharp.csproj', all.filter(f => !isEditor(f)), '');
project('Editor', 'Assembly-CSharp-Editor.csproj', all.filter(isEditor), '<ProjectReference Include="../game/Game.csproj" />');
