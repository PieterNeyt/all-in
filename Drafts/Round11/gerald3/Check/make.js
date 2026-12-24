// Lines.txt becomes gerald.json and LINES.md, and every line is measured in the letters of the game: node Drafts/Round11/gerald3/Check/make.js
const fs=require('fs'),path=require('path'),here=path.join(__dirname,'..'),root=path.join(here,'../../..');
const f=fs.readFileSync(root+'/Assets/Resources/Fonts/Words.ttf'),T={};
for(let i=0;i<f.readUInt16BE(4);i++){const o=12+16*i;T[f.toString('latin1',o,o+4)]=f.readUInt32BE(o+8)}
const em=f.readUInt16BE(T.head+18),many=f.readUInt16BE(T.hhea+34);let map;
for(let i=0;i<f.readUInt16BE(T.cmap+2);i++){const o=T.cmap+f.readUInt32BE(T.cmap+4+8*i+4);if(f.readUInt16BE(o)===4)map=o}
const glyph=c=>{const n=f.readUInt16BE(map+6);for(let i=0;i<n;i+=2)if(f.readUInt16BE(map+14+i)>=c){const from=f.readUInt16BE(map+16+n+i),add=f.readUInt16BE(map+16+2*n+i),at=map+16+3*n+i,far=f.readUInt16BE(at);if(c<from)return 0;return far?f.readUInt16BE(at+far+2*(c-from)):(c+add)&65535}return 0};
const wide=(s,size)=>[...s].reduce((w,c)=>w+f.readUInt16BE(T.hmtx+4*Math.min(glyph(c.charCodeAt(0)),many-1)),0)*size/em;
const rows=(s,size)=>{let n=1,row='';for(const w of s.split(' ')){const next=row?row+' '+w:w;if(wide(next,size)>860){n++;row=w}else row=next}return n};
const old=JSON.parse(fs.readFileSync(here+'/../gerald2/Assets/Resources/Parts/gerald.json','utf8')).lines,all=[];let on,next;
for(const line of fs.readFileSync(__dirname+'/lines.txt','utf8').replace(/\r/g,'').split('\n')){
  if(!line||line[0]==='#')continue;
  const head=/^([a-z]+(?:\.[A-Z]\w+)?)(?: (\d+))?$/.exec(line);
  if(head){on=head[1];next=+(head[2]||1);continue}
  const kept=/^(\d+) (.*)/.exec(line),text=kept?kept[2]:line,id=`gerald.${on}.${kept?kept[1]:next++}`;
  if(kept&&old.find(l=>l.id===id)?.text!==text)throw Error('not the old text: '+id);
  all.push({id,speaker:'Gerald',scene:'night',trigger:'gerald.'+on,text,variants:[]});
}
const mine=all.length;all.push(...old.filter(l=>l.trigger==='gerald.read'));
const same=all.slice(0,mine).filter((l,i)=>all.findIndex(o=>o.text===l.text)!==i);if(same.length)throw Error('twice: '+same.map(l=>l.text));
fs.writeFileSync(here+'/Assets/Resources/Parts/gerald.json','{\n  "lines": [\n'+all.map(l=>'    '+JSON.stringify(l)).join(',\n')+'\n  ]\n}\n');
const shown=t=>Math.max(1.8,t.length/13+.5),lines=all.slice(0,mine);
fs.writeFileSync(here+'/LINES.md',`# All lines of Gerald\nMade by Check/make.js from Check/lines.txt; do not write here. Seconds: how long the words stay. Rows: at subtitle size Small / Medium / Large, without his name above it.\n\n| Id | Occasion | Line | Signs | Seconds | Rows |\n|---|---|---|---|---|---|\n`+lines.map(l=>`| ${l.id.slice(7)} | ${l.trigger.slice(7)} | ${l.text} | ${l.text.length} | ${shown(l.text).toFixed(1)} | ${[21,27,36].map(s=>rows(l.text,s)).join(' / ')} |`).join('\n')+'\n');
const most=lines.reduce((a,b)=>a.text.length>b.text.length?a:b);
console.log(mine,'lines,',mine-lines.filter(l=>old.some(o=>o.id===l.id)).length,'new; longest',most.text.length,most.text);
for(const s of[21,27,36])console.log('size',s,'widest',Math.max(...lines.map(l=>wide(l.text,s))).toFixed(0),'of 860, most rows',Math.max(...lines.map(l=>rows(l.text,s))));
console.log('new voices',(lines.filter(l=>!old.some(o=>o.id===l.id)).reduce((s,l)=>s+(l.text.length/14+.45)*192000,0)/1e6).toFixed(0),'MB wav; over 60:',lines.filter(l=>l.text.length>60).map(l=>l.text));
