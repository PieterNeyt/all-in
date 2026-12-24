// Puts the parts over the frozen base in the real project, the same every time: node Drafts/Round11/merge.js castle net night ...
// Refuses when somebody changed one of the files by hand since the last time.
const fs=require('fs'),path=require('path'),{spawnSync}=require('child_process');
const here=__dirname,root=path.resolve(here,'../..'),next=here+'/Merged.next',now=here+'/Merged';
const clean=s=>!s.endsWith('.meta');
fs.rmSync(next,{recursive:true,force:true});fs.cpSync(here+'/Base/Assets',next+'/Assets',{recursive:true,filter:clean});
for(const part of process.argv.slice(2)){
  for(const list of ['FIXES.md','SHADERS.md']){const f=`${here}/${part}/${list}`;if(!fs.existsSync(f))continue;
    const said=spawnSync(process.execPath,[root+'/AgentScripts/fixes.js',f,'really'],{cwd:next,encoding:'utf8'});
    console.log(part,list,said.stdout.trim().split('\n').pop());if(!said.stdout.includes('WRITTEN')){console.log(said.stdout,said.stderr);process.exit(1)}}
  if(fs.existsSync(`${here}/${part}/Assets`))fs.cpSync(`${here}/${part}/Assets`,next+'/Assets',{recursive:true,filter:clean});
}
const last=fs.existsSync(now)?now:here+'/Base';
const read=f=>fs.existsSync(f)?fs.readFileSync(f):null,same=(a,b)=>a&&b&&a.equals(b);
const files=d=>fs.existsSync(d)?fs.readdirSync(d,{recursive:true}).filter(f=>fs.statSync(d+'/'+f).isFile()&&clean(f)):[];
const change=[],hand=[],have=new Set(files(next));
for(const f of have){const n=read(next+'/'+f),l=read(last+'/'+f),r=read(root+'/'+f);if(same(n,r))continue;if(r&&!same(r,l))hand.push(f);change.push(f)}
if(process.env.DRY){console.log(change.join("\n")||"niets nieuw","\nHAND",hand.join(" "));process.exit()}
if(hand.length){console.log('CHANGED BY HAND:\n'+hand.join('\n'));process.exit(1)}
for(const f of change){fs.mkdirSync(path.dirname(root+'/'+f),{recursive:true});fs.copyFileSync(next+'/'+f,root+'/'+f)}
const gone=files(last).filter(f=>!have.has(f));if(gone.length)console.log('NO LONGER IN ANY PART, still in Assets:\n'+gone.join('\n'));
fs.rmSync(now,{recursive:true,force:true});fs.renameSync(next,now);console.log(change.length,'files put in');
