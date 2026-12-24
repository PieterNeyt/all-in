// Writes FIXES.md from this table; every OLD has to stand exactly once in Merged.
import fs from 'fs';
const M='../../Merged/',G='Assets/Editor/Models/PortraitGallery.cs',D='Assets/Editor/Models/DiningHall.cs',N='Assets/Editor/Models/DiningHallNight.cs';
const t=[
[G,'public static class PortraitGallery','public static partial class PortraitGallery'],
[G,'(Painting + 3, -1.32f, 1.53f), (Painting + 4, 1.32f, 1.53f), (Painting + 2, -1.4f, 4.1f)','(Nearer + 2, -1.32f, 1.53f), (Painting + 4, 1.32f, 1.53f), (Nearer + 1, -1.4f, 4.1f)'],
[G,'(Sitter + 7, 0.72f, 2.05f), (Painting + 1, 0.65f, 3.35f)','(Sitter + 7, 0.72f, 2.05f), (Turned + 2, 0.65f, 3.35f)'],
[G,'(Sitter + 1, 0.66f, 4.55f), (Painting + 1, -0.7f, 4.95f));','(Sitter + 1, 0.66f, 4.55f));'],
[G,'(Sitter + 1, 0.65f, 2.15f), (Sitter + 6, -0.75f, 2.1f)','(Sitter + 1, 0.65f, 2.15f), (Scratched + 1, -0.75f, 2.1f)'],
[G,'(Sitter + 7, 0.6f, 4.4f), (Painting + 4, -0.75f, 3.5f), (Painting + 1, -0.7f, 4.7f));','(Turned + 1, 0.6f, 4.4f), (Painting + 4, -0.75f, 3.5f));'],
[G,'(Painting + 2, -0.9f, 2.1f), (Painting + 1, 0.68f, 3.4f)','(Painting + 2, -0.9f, 2.1f), (Turned + 2, 0.68f, 3.4f)'],
[G,'(Sitter + 6, -0.75f, 2.1f), (Painting + 5, 0f, 3.65f), (Sitter + 2, 0.88f, 4.9f), (Painting + 3, 0f, 4.85f), (Sitter + 4, -0.84f, 4.9f));','(Scratched + 2, -0.75f, 2.1f), (Painting + 5, 0f, 3.65f), (Sitter + 2, 0.88f, 4.9f), (Painting + 3, 0f, 4.85f), (Turned + 1, -0.84f, 4.9f));'],
[G,'(Sitter + 3, 0.6f, 2.15f), (Painting + 3, -0.8f, 3.25f), (Painting + 2, 0.98f, 4f)','(Sitter + 3, 0.6f, 2.15f), (Painting + 2, 0.98f, 4f)'],
[G,'spots.Add(EndWall(end).Spot("Portrait gallery supper", 0f, 5.05f, 0.03f));','spots.Add(EndWall(end).Spot(end < 0f ? "Portrait gallery supper" : "Portrait gallery supper over", 0f, 5.05f, 0.03f));'],
[G,'        Behind(panels);\n','        Behind(panels);\n        Marks(panels);\n'],
[G,'public static GameObject[] Things() => Sitters().Concat(Paintings())','public static GameObject[] Things() => Sitters().Concat(Paintings()).Concat(Dread())'],
[D,'side * PostX, HammerHigh, Frames[frame], side > 0f ? 180f : 0f);\n','side * PostX, HammerHigh, Frames[frame], side > 0f ? 180f : 0f);\n        foreach (RoomPlan.Spot spot in Hanging()) yield return spot;\n'],
[D,'        model.Part("Dirt", null, Vector3.zero, Dirt());\n','        model.Part("Dirt", null, Vector3.zero, Dirt());\n        model.Part("Rug", null, Vector3.zero, Carpet());\n'],
[D,'things.Add(LitSign(i));\n','things.Add(LitSign(i));\n        things.AddRange(Dread());\n'],
[D,'k => Mathf.Lerp(0.03f, 0.004f, k), 8);\n','k => Mathf.Lerp(0.03f, 0.004f, k), 8);\n            RayCandle(model, s, f.At(from.x + way.x * reach, from.y - seat + way.y * reach));\n'],
[N,'i % 2 == 0 ? 0.9f : -0.9f, false);\n','i % 2 == 0 ? 0.9f : -0.9f, false);\n        PulledOff(s, top);\n'],
[N,'Color dull = Filth.Dull(color, 0.45f, 0.8f);','Color dull = Filth.Dull(color, 0.45f, way.y > 0.7f && at.y < 0.01f ? 0.8f * Trodden(at) : 0.8f);'],
];
let out='# look-gallery: changes to existing files (made by Check/fixes.mjs)\n\nNew files: `Assets/Editor/Models/Dragged.cs`, `DiningHallDread.cs`, `PortraitGalleryDread.cs`.\n',last='';
for(const [f,o,n] of t){
  const text=fs.readFileSync(M+f,'utf8').replace(/\r/g,'');if(text.split(o).length!==2)throw f+': '+o;
  // whole lines
  const i=text.indexOf(o),a=text.lastIndexOf('\n',i)+1;let b=text.indexOf('\n',i+o.length-1)+1;
  const old=text.slice(a,b),neu=old.replace(o,()=>n);
  if(f!==last){out+=`\n## ${f}\n`;last=f}
  out+='OLD\n```\n'+old+'```\nNEW\n```\n'+neu+'```\n';
}
fs.writeFileSync('../FIXES.md',out);console.log(t.length,'blocks');
