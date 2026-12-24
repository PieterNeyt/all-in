// edit.js <file> <<< JSON-free pairs separated by lines: @@ old == new
const fs=require('fs'),f=process.argv[2];let x=fs.readFileSync(f,'utf8').replace(/\r/g,'');
const body=fs.readFileSync(0,'utf8').replace(/\r/g,'');
for(const b of body.split('\n@@\n').slice(1)){const [o,n]=b.replace(/\n$/,'').split('\n==\n');const c=x.split(o).length-1;if(c!==1)console.log('MISS',c,o.slice(0,80));else x=x.replace(o,()=>n)}
fs.writeFileSync(f,x);
