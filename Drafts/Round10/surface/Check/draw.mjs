// Draws every material flat at 0.5, 2 and 6 m, before and after, with the shader files themselves on the processor (WARP).
// node draw.mjs <out> <pictures> [names,comma | far:names | rooms | shimmer]
import fs from 'fs';
import path from 'path';
import zlib from 'zlib';
import { execFileSync } from 'child_process';
import { fileURLToPath } from 'url';

const here = path.dirname(fileURLToPath(import.meta.url)).replace(/\\/g, '/'), root = path.resolve(here, '../../../..').replace(/\\/g, '/');
const [,, out, pictures, only] = process.argv;
const dotnet = 'C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe';
fs.mkdirSync(pictures, { recursive: true });

const linear = c => c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4;
const hex = h => [1, 3, 5].map(i => linear(parseInt(h.slice(i, i + 2), 16) / 255));

// The old functions as they are in the game, and what the old Fragment did with them.
const clay = fs.readFileSync(process.env.OLD || root + '/Assets/Shaders/Clay.shader', 'utf8').replace(/\r/g, '');
const cut = (a, b) => clay.slice(clay.indexOf(a), clay.indexOf(b));
const shared = cut('struct Look', '// Bounced light of rooms') + cut('float Hash(', '// Masonry and roof tiles');
const relief = cut('float3 Relief(', '// Gives how much');
const oldBody = clay.slice(clay.indexOf('[branch] if (pattern < 2)'), clay.indexOf('normal = Relief(')).replace(/input\.second\.rgb/g, 'second').replace(/restNormal/g, 'n').replace('saturate(dot(smoothNormal, view))', 'facing');
fs.writeFileSync(out + '/before.hlsl', shared + cut('// Masonry and roof tiles', 'float3 Relief(') + relief +
    `void OldDraw(inout Look look, int pattern, float3 p, float3 dx, float3 dy, float3 n, float facing, float3 second, float scale) { float3 step = abs(dx) + abs(dy);\n${oldBody}}\n`);
fs.writeFileSync(out + '/after.hlsl', shared + relief + fs.readFileSync(here + '/../Assets/Shaders/Indoors.hlsl', 'utf8'));
const stage = fs.readFileSync(here + '/stage.hlsl', 'utf8');
for (const [name, file] of [['BEFORE', 'before'], ['AFTER', 'after']])
    fs.writeFileSync(`${out}/${file} stage.hlsl`, `#define ${name}\n` + stage.replace('PATTERNS', file + '.hlsl'));

const warp = (...a) => execFileSync(dotnet, [out + '/warp/warp.dll', ...a], { stdio: ['ignore', 'pipe', 'inherit'], encoding: 'utf8' });
if (!fs.existsSync(out + '/grit.raw') || process.env.GRIT) warp('grit', out + '/grit.raw');

const P = { Plain: 0, Flowers: 1, Masonry: 3, Tiles: 4, Wood: 5, Cloth: 6, Leather: 7, Metal: 8, Stone: 9, Plaster: 10, Paper: 11, Glazed: 12, Skin: 13 };
// name, kind, before [colour, gloss, metal, pattern, second, scale], after [the same]
export const materials = [
    ['Masonry', 0, ['#7d7580', .14, 0, 'Masonry', '#554e5a', .72], null],
    ['Stone blocks', 0, ['#77707a', .16, 0, 'Metal', '#4d4751', .55], ['#77707a', .16, 0, 'Stone', '#4d4751', 1]],
    ['Stone floor', 1, ['#5f5859', .28, 0, 'Metal', '#3e393c', .55], ['#5f5859', .28, 0, 'Stone', '#3e393c', 1]],
    ['Plaster', 0, ['#9c9384', .06, 0, 'Plain', '#000000', 1], ['#9c9384', .06, 0, 'Plaster', '#6a5847', 1]],
    ['Wallpaper', 0, ['#a8787a', .1, 0, 'Flowers', '#8a5a60', 2.4], ['#a8787a', .1, 0, 'Paper', '#8a5a60', 2.4]],
    ['Striped paper', 0, ['#5f7488', .12, 0, 'Cloth', '#3d4d5c', 1], ['#5f7488', .12, 0, 'Paper', '#3d4d5c', -1]],
    ['Door wood', 0, ['#4a3324', .22, 0, 'Wood', '#1b110b', 1], null],
    ['Carpet', 1, ['#64141d', .12, 0, 'Cloth', '#2c070d', 1], null],
    ['Velvet', 0, ['#74141f', .12, 0, 'Cloth', '#350810', 1], null],
    ['Leather', 0, ['#523a2e', .42, 0, 'Leather', '#35251d', 1], null],
    ['Iron', 0, ['#24232a', .5, .65, 'Metal', '#120f12', 3], null],
    ['Brass', 0, ['#87703f', .55, .8, 'Metal', '#5f4f2d', 2], null],
    ['Bath tiles', 0, ['#2b6a50', .78, 0, 'Plain', '#000000', 1], ['#2b6a50', .78, 0, 'Glazed', '#a09a86', 1]],
    ['Skin', 0, ['#ecb396', .45, 0, 'Plain', '#000000', 1], ['#c99c84', .45, 0, 'Skin', '#8a4d40', 1]],
    ['Plain', 0, ['#625b5c', .25, 0, 'Plain', '#000000', 1], null],
];

const distances = only?.startsWith('far:') ? [7, 10, 14] : [0.5, 2, 6];
const Wide = 420, High = 330, Bytes = Wide * High * 4;
const job = (m, distance, more = {}) => {
    const [color, gloss, metal, pattern, second, scale] = m.paint;
    const { wide = Wide, high = High, screen = 1080, kind = m.kind, height = distance < 1 ? 1.2 : 1.5, aside = 0, power = 5, flat = 0, along = 3.1, floor = [0, 0, 0, 0], floorSecond = [0, 0, 0, 1] } = more;
    return { wide, high, values: [wide, high, screen, kind, distance, height, aside, power, ...hex(color), gloss, ...hex(second), scale, metal, P[pattern], flat, along, ...floor, ...floorSecond] };
};
function run(side, jobs) {
    fs.writeFileSync(out + '/jobs.txt', jobs.map((j, i) => [`${out}/shot${i}.rgba`, j.wide, j.high, j.values.map(v => v.toFixed(6)).join(' ')].join('\t')).join('\n'));
    process.stdout.write(warp('draw', `${out}/${side} stage.hlsl`, out + '/jobs.txt', out + '/grit.raw', '64'));
    return jobs.map((j, i) => new Float32Array(new Uint8Array(fs.readFileSync(`${out}/shot${i}.rgba`)).buffer));
}
const gamma = v => Math.round(255 * Math.max(0, Math.min(1, v <= 0.0031308 ? v * 12.92 : 1.055 * v ** (1 / 2.4) - 0.055)));
function png(file, wide, high, rgb) {
    const crcs = Array.from({ length: 256 }, (_, n) => { for (let k = 0; k < 8; k++) n = n & 1 ? 0xedb88320 ^ n >>> 1 : n >>> 1; return n >>> 0; });
    const crc = b => { let c = 0xffffffff; for (const x of b) c = crcs[(c ^ x) & 255] ^ c >>> 8; return (c ^ 0xffffffff) >>> 0; };
    const chunk = (type, data) => { const b = Buffer.concat([Buffer.from(type), data]), n = Buffer.alloc(4), c = Buffer.alloc(4); n.writeUInt32BE(data.length); c.writeUInt32BE(crc(b)); return Buffer.concat([n, b, c]); };
    const head = Buffer.alloc(13); head.writeUInt32BE(wide); head.writeUInt32BE(high, 4); head[8] = 8; head[9] = 2;
    const rows = Buffer.alloc((wide * 3 + 1) * high);
    for (let y = 0; y < high; y++) rgb.copy(rows, y * (wide * 3 + 1) + 1, y * wide * 3, (y + 1) * wide * 3);
    fs.writeFileSync(file, Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', head), chunk('IDAT', zlib.deflateSync(rows)), chunk('IEND', Buffer.alloc(0))]));
}
function sheet(file, tiles, columns, wide, high, gap = 6) {
    const W = columns * (wide + gap) - gap, H = Math.ceil(tiles.length / columns) * (high + gap) - gap, rgb = Buffer.alloc(W * H * 3, 90);
    tiles.forEach((t, i) => { for (let y = 0; y < high; y++) for (let x = 0; x < wide; x++) for (let c = 0; c < 3; c++)
        rgb[((Math.floor(i / columns) * (high + gap) + y) * W + i % columns * (wide + gap) + x) * 3 + c] = gamma(t[(y * wide + x) * 4 + c]); });
    png(file, W, H, rgb);
}
const light = t => { let s = 0; for (let i = 0; i < t.length; i += 4) s += 0.2126 * t[i] + 0.7152 * t[i + 1] + 0.0722 * t[i + 2]; return s / t.length * 4; };

const chosen = materials.filter(m => !only || ['shimmer', 'rooms'].includes(only) || only.replace('far:', '').split(',').some(n => m[0].toLowerCase().includes(n.toLowerCase())));
if (only === 'shimmer') {
    // The eye moves aside by a third of a pixel at a time: how much does one pixel change from picture to picture?
    for (const distance of [2, 6, 12]) {
        const row = [];
        for (const side of ['before', 'after']) for (const m of chosen) {
            const paint = side === 'after' && m[3] || m[2], tall = Math.tan(34 * Math.PI / 180) * 2 / 1080 * distance;
            const shots = run(side, [0, 1, 2, 3, 4, 5].map(i => job({ kind: m[1], paint }, distance, { aside: i * tall / 3, wide: 200, high: 160 })));
            let sum = 0, n = 0;
            for (let i = 1; i < shots.length; i++) for (let k = 1; k < shots[i].length; k += 4) { sum += Math.abs(gamma(shots[i][k]) - gamma(shots[i - 1][k])); n++; }
            row.push([m[0], side, sum / n]);
        }
        console.log(distance + ' m: ' + chosen.map(m => `${m[0]} ${row.filter(r => r[0] === m[0]).map(r => r[2].toFixed(2)).join(' > ')}`).join(', '));
    }
} else if (only === 'rooms') {
    const look = (side, m, floor, floorSecond) => job({ kind: 2, paint: side === 'after' && m[3] || m[2] }, 4.2, { wide: 860, high: 560, screen: 560, height: 1.6, aside: 0.6, power: 6, along: 4.4, floor: [...hex(floor), side === 'after' ? 9 : 8], floorSecond: [...hex(floorSecond), side === 'after' ? 1 : .55] });
    const list = ['Masonry', 'Wallpaper', 'Plaster', 'Striped paper'].map(n => materials.find(m => m[0] === n));
    const all = ['before', 'after'].map(side => run(side, list.map(m => look(side, m, '#5f5859', '#3e393c'))));
    sheet(pictures + '/rooms.png', list.flatMap((_, i) => [all[0][i], all[1][i]]), 2, 860, 560);
    list.forEach((m, i) => console.log(m[0], 'brightness', light(all[0][i]).toFixed(4), '>', light(all[1][i]).toFixed(4)));
} else for (const m of chosen) {
    const shots = ['before', 'after'].map(side => run(side, distances.map(d => job({ kind: m[1], paint: side === 'after' && m[3] || m[2] }, d))));
    sheet(`${pictures}/${m[0].toLowerCase()}.png`, shots.flat(), 3, Wide, High);
    console.log(m[0].padEnd(14), `brightness at ${distances.join(', ')} m`, [0, 1, 2].map(i => `${light(shots[0][i]).toFixed(4)} > ${light(shots[1][i]).toFixed(4)}`).join('   '));
}
