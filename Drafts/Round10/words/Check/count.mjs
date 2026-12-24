// Words that every player gets before the dinner, whatever they do: what the story always says, the paper, the notices and the keys. node count.mjs <project> <copy with the blocks>
import fs from 'fs';import {execFileSync} from 'child_process';
const [,,root,copy]=process.argv, old=f=>execFileSync('git',['-C',root,'show','HEAD:'+f],{encoding:'utf8'}), now=f=>fs.readFileSync(`${copy}/${f}`,'utf8');
const count=t=>t.replace(/\\n|\\"|\{[^}]*\}/g,' ').split(/\s+/).filter(w=>/[A-Za-z0-9]/.test(w)).length;
const said=(read,file,want)=>JSON.parse(read(file)).lines.filter(l=>want.includes(l.id.slice(0,l.id.lastIndexOf('.')))).map(l=>l.text).join(' ');
for(const [name,read] of [['before',old],['after',now]]){
 const story=[...read('Assets/Scripts/Story.cs').matchAll(/Say\("(\w+)"/g)].map(m=>m[1]);
 const hall=count(said(read,'Assets/Resources/lines.json',story));
 const castle=count(said(read,'Assets/Resources/Parts/castle.json',['castle.hour19','castle.hour21','castle.hour23',...(name=='before'?['castle.hour20','castle.hour22']:[]),'castle.midnight']));
 const g=read('Assets/Scripts/GuideRules.cs'), lit=(re)=>[...g.matchAll(re)].map(m=>m[1]).join(' ');
 const paper=name=='before'?count(g.slice(g.indexOf('Letter')).split(';')[0].match(/"(?:[^"\\]|\\.)*"/g).join(' ')):count(g.match(/Letter = "([^"]*)"/)[1]);
 const other=name=='before'?count((g.match(/EnteredHall = "([^"]*)"/)||['',''])[1])+count('Walk Run Jump Crouch Use Focus')+count('dinner at 12 N plan'):count(g.match(/Served = "([^"]*)"/)[1])+count('Walk Run Tug the chain Be the other one');
 console.log(name,{hall,castle,paper,other,all:hall+castle+paper+other});}
