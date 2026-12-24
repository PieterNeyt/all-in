// Every sound name in the code against the files: node Drafts/Round11/mix2/Check/names.js [folder with Assets, or Merged]
const fs=require('fs'),path=require('path');const root=path.resolve(__dirname,'../../../..'),code=process.argv[2]||root+'/Drafts/Round11/Merged/Assets';
const base=n=>n.replace(/[ 1234]+$/,''),files=fs.readdirSync(root+'/Assets/Sounds').filter(f=>f.endsWith('.wav')).map(f=>f.slice(0,-4)),groups=new Set(files.map(base));
const walk=d=>fs.readdirSync(d,{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(d+'/'+e.name):e.name.endsWith('.cs')?[d+'/'+e.name]:[]);
const made=new Set(),asked=new Map();const ask=(n,f)=>asked.set(n,(asked.get(n)||new Set()).add(path.basename(f)));
const all=walk(code).map(f=>[f,fs.readFileSync(f,'utf8')]);
for(const [f,s] of all)for(const m of s.matchAll(/batch\.(?:Air|Short|Four)\("([^"]+)"/g))made.add(base(m[1]));
for(const [f,s] of all){
  if(/Editor\/(Sounds|Trailer)\//.test(f))continue;
  // Straight into a call: every name before the end of the line.
  for(const m of s.matchAll(/(?:[Mm]ixer(?:\.Here)?|Here)\.(?:Play|Loop|Keep|Sting|Credits|Frighten|Piece)\((.*)/g)){const first=m[1].split(/, (?![^"]*"[^"]*$)/)[0];for(const n of first.matchAll(/"([^"]+)"/g))ask(base(n[1]),f)}
  // Lists to unpack, clips of the scene builder, and helpers.
  for(const m of s.matchAll(/string\[\] (?:Sounds|LayerNames|FarNames)[^;]*;/g))for(const n of m[0].matchAll(/"([^"]+)"/g))ask(base(n[1]),f);
  for(const m of s.matchAll(f.includes("/Editor/")?/\bClip\((?:\$)?"([^"{]+)[{"]/g:/\b(?:Clip|Sound|Flat)\((?:\$)?"([^"{]+)[{"]/g))ask(base(m[1]),f);
  for(const m of s.matchAll(/static string FallOf[\s\S]*?\n    }/g))for(const n of m[0].matchAll(/return "([^"]+)"/g))ask(base(n[1]),f);
  if(f.endsWith('NightBegin.cs'))for(const m of s.matchAll(/ Spot\([^;]*;/g)){const n=[...m[0].matchAll(/"([^"]+)"/g)][1];if(n)ask(base(n[1]),f)}
  // Anything else that has the name of a sound somebody makes.
  for(const m of s.matchAll(/"([^"\n]+)"/g))if(made.has(base(m[1])))ask(base(m[1]),f);
}
for(const s of ['stone','wood','carpet','tiles','water'])ask('Step '+s,'Mixer.cs');
const rooms=all.find(([f])=>f.endsWith('Scripts/Mixer.cs'))[1].match(/\)\[\] Rooms =[\s\S]*?};/)[0];for(const m of rooms.matchAll(/\("[^"]+", "([^"]+)"/g))ask(m[1],'Mixer.cs');
let bad=0;for(const [n,f] of asked)if(!groups.has(n)){bad++;console.log('NO FILE',n,made.has(n)?'(is made in code)':'(nobody makes it)','in',[...f].join(' '))}
console.log(asked.size,'names,',bad,'without a file');
