// Writes Assets/Resources/Parts/notes.json: what the host says about the papers. Run: node Check/lines.mjs
import { writeFileSync, mkdirSync } from 'fs';
import { dirname, join } from 'path';
import { fileURLToPath } from 'url';

const slips = {
    room: 'One of you wanted so much to stay in a room. It was my idea of a compliment.',
    wall: 'The wall says thank you. One of you knows which wall.',
    painting: 'Somebody was chosen in the gallery tonight. He has moved closer to the frame.',
    sight: 'One of you was watched all evening. Not only by me.',
    race: 'Such a hurry at the doors. One of you had been told that something was waiting.',
    afteryou: 'So polite at the doors. For one of you it was only politeness.',
    slack: 'The chain slept badly. One of you had promised me.',
    crouch: 'One of you took such an interest in the knees of the other.',
    jump: 'The floor heard that somebody had to make somebody jump. It is hurt.',
    eyes: 'There is nothing on anybody\'s face. I only wrote that there was.',
    pace: 'Somebody was finally asleep down there. One of you knew that.',
    near: 'One of you was asked to keep a distance. I only mention it.',
    tug: 'That was not the chain, by the way. I have it in writing.',
    agree: 'One of you said yes all evening, and one of you no. It was the same question.',
    circle: 'One of you walked such a nice round circle. We used to do that with candles.',
    ceiling: 'One of you did not dare to look up. That was wise. The other one was seen.',
    shoulder: 'One of you kept looking over a shoulder. It was a great help.',
    doors: 'The doors had a complaint about one of you. I passed it on in writing.',
    host: 'One of you was so kind not to look at me. I was not dressed.',
    small: 'Somebody was in one of my small rooms. I heard no apology. Or I heard it twice.',
    back: 'One of you turned a back on the other. On request. It was lovely.',
};
const line = (id, scene, [text, ...variants]) => JSON.stringify({ id, speaker: 'Host', scene, trigger: '', text, variants });
const lines = [
    line('notes.private.1', 'castle', ['That was private.', 'I wrote that for one pair of eyes.', 'And I had folded it so nicely.', 'Now I have to write another one.']),
    line('notes.shown.1', 'dining', ['One of you showed a paper to the other. I am not angry. I have made a note of it.', 'Somebody at this table cannot keep a secret. It is not the armour.']),
    ...Object.entries(slips).map(([name, text]) => line(`slip.${name}.1`, 'dining', [text])),
];
const to = join(dirname(fileURLToPath(import.meta.url)), '../Assets/Resources/Parts/notes.json');
mkdirSync(dirname(to), { recursive: true });
writeFileSync(to, `{\n  "lines": [\n${lines.map(l => '    ' + l).join(',\n')}\n  ]\n}\n`);
console.log(lines.length, 'lines');
