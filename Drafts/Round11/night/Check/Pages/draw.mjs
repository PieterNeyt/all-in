import fs from 'fs';
import zlib from 'zlib';
// Every page is a row of its three drawings, two pages side by side.
const [from, file] = process.argv.slice(2), drawings = fs.readFileSync(from, 'utf8').trimEnd().split('\n');
const w = 320, h = 130, rows = Math.ceil(drawings.length / 6), W = w * 6, H = h * rows, px = new Uint8Array(W * H * 3).fill(205);
drawings.forEach((line, n) => {
    const page = Math.floor(n / 3), ox = (page % 2 * 3 + n % 3) * w + w / 2, oy = Math.floor(page / 2) * h + h / 2 + 2;
    const v = line.split(' ').map(s => s.split(',').map(Number)).map(([x, y, ...c]) => [ox + x / 2, oy - y / 2, c]);
    for (let i = 0; i + 2 < v.length; i += 3) {
        const [a, b, c] = v.slice(i, i + 3), area = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0]);
        if (!area) continue;
        for (let y = Math.max(0, Math.floor(Math.min(a[1], b[1], c[1]))); y <= Math.min(H - 1, Math.max(a[1], b[1], c[1])); y++) for (let x = Math.max(0, Math.floor(Math.min(a[0], b[0], c[0]))); x <= Math.min(W - 1, Math.max(a[0], b[0], c[0])); x++) {
            const p = [x + 0.5, y + 0.5], e = (s, t) => ((t[0] - s[0]) * (p[1] - s[1]) - (t[1] - s[1]) * (p[0] - s[0])) / area;
            if (e(a, b) >= -0.2 && e(b, c) >= -0.2 && e(c, a) >= -0.2) for (let k = 0; k < 3; k++) px[(y * W + x) * 3 + k] = a[2][k] * 255;
        }
    }
});
const raw = Buffer.alloc(H * (W * 3 + 1));
for (let y = 0; y < H; y++) raw.set(px.subarray(y * W * 3, (y + 1) * W * 3), y * (W * 3 + 1) + 1);
const chunk = (type, data) => { const body = Buffer.concat([Buffer.from(type), data]), out = Buffer.alloc(body.length + 8); out.writeUInt32BE(data.length); body.copy(out, 4); out.writeUInt32BE(zlib.crc32(body), body.length + 4); return out; };
const head = Buffer.alloc(13); head.writeUInt32BE(W); head.writeUInt32BE(H, 4); head.set([8, 2, 0, 0, 0], 8);
fs.writeFileSync(file, Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', head), chunk('IDAT', zlib.deflateSync(raw)), chunk('IEND', Buffer.alloc(0))]));
