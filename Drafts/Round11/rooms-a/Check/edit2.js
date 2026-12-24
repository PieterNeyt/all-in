// The loose corner of a runner stands high enough for something small.
const fs=require('fs'),here=__dirname,root=here+'/../../Base';
let t=fs.readFileSync(root+'/Assets/Editor/Models/Stonework.cs','utf8').replace(/\r/g,'');
const a='            return V((c * 2f - 1f) * width, 0.05f * r * r - under, -r * reach);';
if(t.split(a).length!==2)throw 'flap';
t=t.replace(a,`            float x = (c * 2f - 1f) * width;
            return V(x, 0.03f * r * r + Hideouts.Lump(r * reach, Mathf.Abs(x)) * Mathf.SmoothStep(1f, 0f, (r - 0.7f) / 0.3f) - under, -r * reach);`);
fs.writeFileSync(here+'/Edited/Stonework.cs',t);
