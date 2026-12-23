// Writes FIXES.md from the blocks below and tries it on a copy of Bedroom.cs: node make.mjs <copy>
import fs from 'node:fs';
const here = import.meta.dirname, root = here + '/../../../..', path = 'Assets/Editor/Models/Bedroom.cs';
const real = fs.readFileSync(`${root}/${path}`, 'utf8').replaceAll('\r\n', '\n');
const cut = (from, to) => real.slice(real.indexOf(from), real.indexOf(to));
const window = cut('    static Sculpt Window()\n', '    // Looks along +z with its back against the wall.\n    static Sculpt Fireplace()');
const fire = '    // Looks along +z with its back against the wall.\n    static Sculpt Fireplace()\n';
const blocks = [
  ['The class gets a second file, BedroomThings.cs', 'public static class Bedroom\n', 'public static partial class Bedroom\n'],
  ['The old chair now stands at the desk', 'CasesTurn = 9f, ChairTurn = 114f,', 'CasesTurn = 9f, ChairTurn = 14f,'],
  ['', 'ChairPlace = new Vector3(-3.95f, 0f, 2.35f)', 'ChairPlace = new Vector3(3.05f, 0f, 3.36f)'],
  ['The back wall stops where the bay begins', 'new Box("Back", new Vector3(0f, 3f, 4.73f), new Vector3(12f, 6f, 0.54f)),\n            new Box("Back corner left", new Vector3(-5.23f, 3f, 4.23f), new Vector3(1.6f, 6f, 0.5f), new Vector3(0f, -45f, 0f)),',
    'new Box("Back", new Vector3(1.3f, 3f, 4.73f), new Vector3(9.4f, 6f, 0.54f)),'],
  ['', 'new Box("Left, past the port", new Vector3(-5.73f, 3f, 2.975f), new Vector3(0.54f, 6f, 4.05f)),', 'new Box("Left, past the port", new Vector3(-5.73f, 3f, 1.7f), new Vector3(0.54f, 6f, 1.5f)),'],
  ['', '            new Box("Old books", BooksPlace + new Vector3(0f, 0.13f, 0f), new Vector3(0.28f, 0.26f, 0.32f)),\n        },',
    `            new Box("Old books", BooksPlace + new Vector3(0f, 0.13f, 0f), new Vector3(0.28f, 0.26f, 0.32f)),
            new Box("Night chair", NightChairPlace + new Vector3(0f, 0.33f, 0f), new Vector3(0.92f, 0.66f, 0.72f), new Vector3(0f, NightChairTurn, 0f)),
            new Box("Night chair back", Beside(NightChairPlace, NightChairTurn, new Vector3(0f, 0.95f, -0.29f)), new Vector3(0.84f, 1f, 0.26f), new Vector3(0f, NightChairTurn, 0f)),
            new Box("Night table", NightTablePlace + new Vector3(0f, 0.29f, 0f), new Vector3(0.38f, 0.58f, 0.38f)),
            new Box("Desk", DeskPlace + new Vector3(0f, 0.385f, -0.3f), new Vector3(1.46f, 0.77f, 0.62f)),
            new Box("Desk shelf", DeskPlace + new Vector3(0f, 0.95f, -0.1f), new Vector3(1.4f, 0.4f, 0.2f)),
            new Box("Stool", StoolPlace + new Vector3(0f, 0.26f, 0f), new Vector3(0.34f, 0.52f, 0.34f)),
        }.Concat(BaySolid()).ToArray(),`],
  ['The moon moves along with the window; the desk gets the one new light, without shadow', '            // Stands in the window, so the bars and the branches fall across the floor and the bed.\n            new Lamp("Moon", "#a9c4ff", new Vector3(-6.2f, 2.9f, 2.55f), 13f, 22f, true),',
    '            // Behind the bay, so the bars and the ears of the chair fall across the floor and the bed.\n            new Lamp("Moon", "#a9c4ff", new Vector3(-6.2f, 2.9f, 3.12f), 13f, 26f, true),\n            new Lamp("Desk", "#ffb765", new Vector3(3.6f, 1.3f, 3.95f), 3.2f, 5f),'],
  ['', 'new Spot("Window", new Vector3(-4.9f, 0f, 2.1f), -90f),', 'new Spot("Window", new Vector3(-4.35f, 0f, 2.5f), -45f), new Spot("Night chair", new Vector3(-3.55f, 0.5f, 3f), 78f), new Spot("Desk", new Vector3(3.05f, 0f, 2.75f), 0f),'],
  ['', '            new Spot("Toilet", ToiletPlace, 90f), \n', `            new Spot("Toilet", ToiletPlace, 90f),
            new Spot("Bedroom night chair", NightChairPlace, NightChairTurn), new Spot("Bedroom night table", NightTablePlace, 60f), new Spot("Bedroom round rug", NightChairPlace, NightChairTurn), new Spot("Bedroom desk", DeskPlace, 180f), new Spot("Bedroom stool", StoolPlace, 200f), new Spot("Bedroom wall things", Vector3.zero),
`],
  ['', 'Single("Bedroom litter", AddLitter),\n    };', 'Single("Bedroom litter", AddLitter),\n    }.Concat(MoreThings()).ToArray();'],
  ['', '        model.Part("Window", null, Vector3.zero, Window());\n        model.Part("Window curtains", null, Vector3.zero, WindowCurtains());\n        model.Part("Night", null, Vector3.zero, NightSky());\n', '        AddBay(model);\n'],
  ['The left wall stops at the bay', '        Pierced(s, Mortar, Castle.Dark, Left, 1.4f, HalfZ - Cut, Spring, WindowArch, WallThick);', '        Flat(s, Mortar, Left, 1.4f, BayLow, 0f, Spring);'],
  ['', '        Courses(s, Stone, Left, -HalfZ, HalfZ - Cut, 0f, HoleHigh, 10, 50, Tiled(-HalfZ, BathEnd - 0.09f), Hole(PortZ), WindowArch.Wider(WindowStones));\n        Courses(s, Stone, Left, -HalfZ, HalfZ - Cut, HoleHigh, Spring, 1, 0);', '        Courses(s, Stone, Left, -HalfZ, BayLow, 0f, HoleHigh, 10, 50, Tiled(-HalfZ, BathEnd - 0.09f), Hole(PortZ));\n        Courses(s, Stone, Left, -HalfZ, BayLow, HoleHigh, Spring, 1, 0);'],
  ['', 'Foot(s, Left, 1.54f, HalfZ - Cut);', 'Foot(s, Left, 1.54f, BayLow);'],
  ['The back wall too; over the bay only the vault and its edge stay', '    // With its two corners cut off.\n', '    // One corner is cut off, in the other stands the bay.\n'],
  ['', 'new[] { (Back, -half, half), (left, 0f, slant), (right, 0f, slant) })', 'new[] { (Back, BayRight, half), (right, 0f, slant) })'],
  ['', '        Crack(s, Back, H(1.5f, 5.3f), H(2.35f, 4.31f), 0.018f);', '        foreach ((Face f, float from, float to) in new[] { (Back, -half, BayRight), (left, 0f, slant) })\n        {\n            Gable(s, f, from, to);\n            Edge(s, f, from, to);\n        }\n        Crack(s, Back, H(1.5f, 5.3f), H(2.35f, 4.31f), 0.018f);'],
  ['The cobweb of the cut corner hangs in the bay now', '        // High up in the cut corner beside the window.\n        Web(s, V(-4.85f, 3.65f, 3.75f), 6, 0.002f, V(-5.44f, 3.95f, 3.5f), V(-5.44f, 3.2f, 3.55f), V(-5.03f, 3.05f, 4.02f), V(-4.6f, 3.4f, 4.4f), V(-4.45f, 3.95f, 4.44f), V(-5f, 4.05f, 4.05f));',
    '        // High up in the bay, between two windows.\n        Web(s, V(-4.75f, 3.75f, 4.4f), 6, 0.002f, V(-5.1f, 4.17f, 4.4f), V(-5.02f, 3.4f, 4.61f), V(-4.76f, 3.1f, 4.74f), V(-4.5f, 3.5f, 4.77f), V(-4.35f, 4.17f, 4.6f));'],
  ['Two pieces of litter make room for the chair', 'Heap(floor, Shirt, V(-3.3f, 0f, 3.35f), 35f, 0.36f, 0.24f, 0.09f);', 'Heap(floor, Shirt, V(-2.05f, 0f, 2.75f), 70f, 0.33f, 0.2f, 0.08f);'],
  ['', 'V(-3.45f, 0.052f, 4.39f), lying * Vector3.right', 'V(-3.2f, 0.052f, 4.37f), lying * Vector3.right'],
  ['Nothing uses the old window any more', '    const float WindowStones = 0.16f;\n    static readonly Arch WindowArch = new Arch(2.55f, 0.45f, 1f, 2.75f, 3.6f, 0.03f), FireArch', '    static readonly Arch FireArch'],
  ['', window + fire, fire],
];
let text = '# The bedroom: round bay, the chair of the host, a desk\n\nBedroom.cs only; the rest is new in BedroomThings.cs. The blocks were tried in this order. Every OLD occurs exactly once.\n';
let last = real;
blocks.forEach(([title, old, now], i) => {
  const n = last.split(old).length - 1;
  if (n !== 1 || real.split(old).length !== 2) { console.log(`Block ${i + 1} (${title}) occurs ${n} times: ${old.slice(0, 80)}`); process.exitCode = 1; }
  last = last.replace(old, () => now);
  const strip = t => t.endsWith('\n') ? t.slice(0, -1) : t;
  text += `\n${title ? `## ${title}\n` : ''}\n${path}\nOLD\n\`\`\`\n${strip(old)}\n\`\`\`\nNEW\n\`\`\`\n${strip(now)}\n\`\`\`\n`;
});
fs.writeFileSync(`${here}/../FIXES.md`, text);
// Once more, now as somebody who only has FIXES.md.
let read = real;
const found = [...text.matchAll(/OLD\n```\n([\s\S]*?)\n```\nNEW\n```\n([\s\S]*?)\n```/g)];
if (found.length !== blocks.length) throw new Error(`${found.length} blocks read, ${blocks.length} written`);
for (const [, old, now] of found) { if (read.split(old).length !== 2) throw new Error('Not once: ' + old.slice(0, 80)); read = read.replace(old, () => now); }
fs.mkdirSync(process.argv[2], { recursive: true });
fs.writeFileSync(process.argv[2] + '/Bedroom.cs', read);
console.log(`${blocks.length} blocks`);
