// Joins pictures: node sheet.js out.png a.png b.png ... (two in a row, halved)
const fs=require('fs'),z=require('zlib');const rd=f=>{const b=fs.readFileSync(f),w=b.readUInt32BE(16),h=b.readUInt32BE(20);let p=33,d=[];while(p<b.length){const n=b.readUInt32BE(p),k=b.toString('latin1',p+4,p+8);if(k=='IDAT')d.push(b.subarray(p+8,p+8+n));p+=12+n}return{w,h,r:z.inflateSync(Buffer.concat(d))}};
const[,,out,...fsx]=process.argv,im=fsx.map(rd),w=im[0].w,h=im[0].h,W=w*2,H=h*Math.ceil(im.length/2),raw=Buffer.alloc((W*3+1)*H);
im.forEach((m,i)=>{for(let y=0;y<h;y++)m.r.copy(raw,(Math.floor(i/2)*h+y)*(W*3+1)+1+(i%2)*w*3,y*(w*3+1)+1,(y+1)*(w*3+1))});
const ch=(k,d)=>{const b=Buffer.concat([Buffer.from(k),d]),o=Buffer.alloc(b.length+8);o.writeUInt32BE(d.length);b.copy(o,4);o.writeUInt32BE(z.crc32(b),b.length+4);return o};
const hd=Buffer.alloc(13);hd.writeUInt32BE(W);hd.writeUInt32BE(H,4);hd[8]=8;hd[9]=2;fs.writeFileSync(out,Buffer.concat([Buffer.from([137,80,78,71,13,10,26,10]),ch('IHDR',hd),ch('IDAT',z.deflateSync(raw)),ch('IEND',Buffer.alloc(0))]));
