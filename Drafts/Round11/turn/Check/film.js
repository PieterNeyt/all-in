const fs=require('fs'),d=__dirname+'/';const rd=f=>fs.readFileSync(d+f,'utf8').replace(/\r/g,'');
let r=rd('Rest.cs').replace('public DemonDrops Drops; }','public DemonDrops Drops; public DemonTurn.Things Turn; }');fs.writeFileSync(d+'Rest.cs',r);
let c=rd('Look.csproj').replace('Night/DemonS*.cs','Night/DemonT*.cs;$(Scripts)/Night/DemonS*.cs').replace('/After.cs"/>','/After.cs;$(MSBuildProjectDirectory)/Shoot.cs"/>');fs.writeFileSync(d+'Look.csproj',c);
let a=rd('After.cs').replace('static partial void More(string folder, string[] what)\n    {','static partial void More(string folder, string[] what)\n    {\n        Shoot(folder, what);');fs.writeFileSync(d+'After.cs',a);
let l=rd('look.sh').replace('gore-look','turn-look').replace('node "$root/AgentScripts/fixes.js" "$here/../FIXES.md" really','node "$root/AgentScripts/fixes.js" "$here/../FIXES.md" really Demon.cs');fs.writeFileSync(d+'look.sh',l);
