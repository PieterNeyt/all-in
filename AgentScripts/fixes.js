// Applies the OLD/NEW blocks of a FIXES.md: node AgentScripts/fixes.js <file> [really]
const fs=require('fs');const rd=f=>fs.readFileSync(f,'utf8').replace(/\r/g,'');
let file=null,old=null,n=0,bad=0;const text={},L=rd(process.argv[2]).split('\n');
for(let i=0;i<L.length;i++){
  const h=L[i].match(/(Assets\/[\w\/ .-]+?\.(?:cs|json|shader))/);if(h&&!L[i].startsWith('OLD'))file=h[1];
  const kind=/^\W*(old|new)\b/i.exec(L[i]);if(!kind)continue;
  let body=null;
  if((L[i+1]||'').startsWith('```')){const b=[];for(i+=2;!L[i].startsWith('```');i++)b.push(L[i]);body=b.join('\n')+'\n';}
  if(kind[1].toLowerCase()==='old'){old=body;continue}
  if(old===null)continue;
  let x=text[file]??rd(file);if(x.split(old).length!==2){old=old.slice(0,-1);body=(body??"").replace(/\n$/,"")}const c=x.split(old).length-1;
  if(c!==1){console.log('MISS',c,file,old.slice(0,90));bad++}else{text[file]=x.replace(old,()=>body??'');n++}
  old=null;
}
if(process.argv[3]&&!bad)for(const f in text){if(f.endsWith('.json'))JSON.parse(text[f]);fs.writeFileSync(f,text[f])}
console.log(n,'fit,',bad,'miss',process.argv[3]&&!bad?'WRITTEN':'not written');
