// Sounds as rows of numbers: reading, bending, placing, and the hall around them. No choices about the trailer in here.
import fs from 'fs';
export const Rate = 48000;

export function read(file) {
    const b = fs.readFileSync(file);
    let at = 12, channels = 0, rate = 0, bits = 0;
    while (at + 8 <= b.length) {
        const kind = b.toString('ascii', at, at + 4), size = b.readUInt32LE(at + 4);
        at += 8;
        if (kind === 'fmt ') [channels, rate, bits] = [b.readInt16LE(at + 2), b.readInt32LE(at + 4), b.readInt16LE(at + 14)];
        if (kind === 'data') {
            if (bits !== 16) throw new Error(`${file} has ${bits} bits, wanted 16.`);
            const count = Math.floor(Math.min(size, b.length - at) / 2 / channels);
            return { rate, sides: Array.from({ length: channels }, (_, c) => Float32Array.from({ length: count }, (_, i) => b.readInt16LE(at + (i * channels + c) * 2) / 32768)) };
        }
        at += size + size % 2;
    }
    throw new Error(`${file} has no sound in it.`);
}

export function write(file, [left, right]) {
    const b = Buffer.alloc(44 + left.length * 8);
    b.write('RIFF', 0); b.writeUInt32LE(b.length - 8, 4); b.write('WAVEfmt ', 8); b.writeUInt32LE(16, 16); b.writeUInt16LE(3, 20); b.writeUInt16LE(2, 22);
    b.writeUInt32LE(Rate, 24); b.writeUInt32LE(Rate * 8, 28); b.writeUInt16LE(8, 32); b.writeUInt16LE(32, 34); b.write('data', 36); b.writeUInt32LE(left.length * 8, 40);
    for (let i = 0; i < left.length; i++) { b.writeFloatLE(left[i], 44 + i * 8); b.writeFloatLE(right[i], 48 + i * 8); }
    fs.writeFileSync(file, b);
}

// Two poles, 12 dB an octave.
function pass(x, hz, isHigh) {
    const w = 2 * Math.PI * Math.min(hz, Rate * 0.45) / Rate, c = Math.cos(w), a = Math.sin(w) / Math.SQRT2, n = 1 + a;
    const b1 = isHigh ? -(1 + c) / n : (1 - c) / n, b0 = Math.abs(b1) / 2, a1 = -2 * c / n, a2 = (1 - a) / n, y = new Float32Array(x.length);
    let x1 = 0, x2 = 0, y1 = 0, y2 = 0;
    for (let i = 0; i < x.length; i++) { const v = b0 * (x[i] + x2) + b1 * x1 - a1 * y1 - a2 * y2; [x2, x1, y2, y1] = [x1, x[i], y1, v]; y[i] = v; }
    return y;
}
export const low = (x, hz) => pass(x, hz, false), high = (x, hz) => pass(x, hz, true);

// The loudest tenth of a second is 0 dB; where that is, and where it first comes up.
function level(sides) {
    const size = Rate / 10, sum = new Float64Array(sides[0].length + 1);
    for (let i = 0; i < sides[0].length; i++) sum[i + 1] = sum[i] + sides.reduce((s, x) => s + x[i] * x[i], 0) / sides.length;
    let most = 0, top = 0;
    for (let i = 0; i + 1 < sum.length; i += 240) { const end = Math.min(sum.length - 1, i + size), s = (sum[end] - sum[i]) / size; if (s > most) [most, top] = [s, i]; }
    const peak = sides[0].reduce((m, v) => Math.max(m, Math.abs(v)), 0);
    return { size: Math.sqrt(most), top, onset: sides[0].findIndex(v => Math.abs(v) > peak * 0.3) };
}

// how: db, the loudest tenth of a second; rate, a number or a function of the seconds that went by; from and long in seconds; into and out, fades;
// low and high, filters; drive, makes overtones, so that a deep sound is also there on a small speaker; isBack plays it backwards.
export function bend({ rate, sides }, how) {
    const speed = typeof how.rate === 'function' ? how.rate : () => how.rate ?? 1, first = (how.from ?? 0) * rate, long = sides[0].length;
    const places = [];
    for (let at = first, i = 0; at < long - 2 && i < (how.long ?? 1e9) * Rate; i++) { places.push(at); at += speed(i / Rate) * rate / Rate; }
    let out = sides.map(x => Float32Array.from(places, at => { const k = Math.floor(at), t = at - k, a = x[k - 1] ?? 0, b = x[k], c = x[k + 1], d = x[k + 2] ?? 0; return b + 0.5 * t * (c - a + t * (2 * a - 5 * b + 4 * c - d + t * (3 * (b - c) + d - a))); }));
    if (how.isBack) out.forEach(x => x.reverse());
    if (how.high) out = out.map(x => high(x, how.high));
    if (how.low) out = out.map(x => low(x, how.low));
    if (how.drive) { const l = level(out).size; out = out.map(x => high(x.map(v => Math.tanh(how.drive * v / l + 0.4) - Math.tanh(0.4)), 25)); }
    const into = (how.into ?? 0.002) * Rate, away = (how.out ?? 0.03) * Rate, l = level(out), loud = 10 ** (how.db / 20) / l.size, n = out[0].length, most = 5 * 10 ** (how.db / 20);
    // A click is at most 14 dB above the body of its sound, else one step takes all the room there is.
    out.forEach(x => { for (let i = 0; i < n; i++) x[i] = most * Math.tanh(x[i] * loud / most) * Math.min(1, i / into, (n - 1 - i) / away); });
    return { sides: out, top: l.top / Rate, onset: l.onset / Rate };
}

export class Track {
    constructor(seconds) { this.sides = [0, 1].map(() => new Float32Array(Math.round(seconds * Rate))); }
    // Side: -1 left, 1 right. What still sounds at the end stops there within 25 ms.
    add(at, sound, side = 0, loud = 1, end = Infinity) {
        const first = Math.round(at * Rate), stop = Math.min(this.sides[0].length, Math.round(end * Rate)), pan = [Math.cos((side + 1) * Math.PI / 4), Math.sin((side + 1) * Math.PI / 4)].map(x => x * Math.SQRT2 * loud);
        this.sides.forEach((to, s) => { const x = sound[s] ?? sound[0]; for (let i = Math.max(0, -first); i < x.length && first + i < stop; i++) to[first + i] += x[i] * pan[s] * Math.min(1, (stop - first - i) / 1200); });
    }
}

function fourier(re, im) {
    const n = re.length;
    for (let i = 1, j = 0; i < n; i++) { let bit = n >> 1; for (; j & bit; bit >>= 1) j ^= bit; j ^= bit; if (i < j) { [re[i], re[j]] = [re[j], re[i]]; [im[i], im[j]] = [im[j], im[i]]; } }
    for (let len = 2; len <= n; len <<= 1) {
        const half = len >> 1, cos = new Float64Array(half), sin = new Float64Array(half);
        for (let k = 0; k < half; k++) { cos[k] = Math.cos(2 * Math.PI * k / len); sin[k] = -Math.sin(2 * Math.PI * k / len); }
        for (let i = 0; i < n; i += len) for (let k = 0; k < half; k++) {
            const a = i + k, b = a + half, x = re[b] * cos[k] - im[b] * sin[k], y = re[b] * sin[k] + im[b] * cos[k];
            re[b] = re[a] - x; im[b] = im[a] - y; re[a] += x; im[a] += y;
        }
    }
}

// A stone hall: noise that dies out in so many seconds, the high tones first. Left and right have their own.
export function hall(sides, seconds, dark) {
    let seed = 7;
    const chance = () => (seed = (seed * 48271) % 2147483647) / 1073741823.5 - 1, tail = Math.round(seconds * 1.1 * Rate), size = 2 ** Math.ceil(Math.log2(sides[0].length + tail));
    return sides.map(x => {
        const noise = Float32Array.from({ length: tail }, chance), dull = low(noise, dark), dullest = low(noise, dark / 5);
        const answer = noise.map((_, i) => { const t = i / Rate, fade = t / seconds; return t < 0.012 ? 0 : 10 ** (-3 * fade) * (dull[i] * Math.exp(-4 * fade) + dullest[i] * 1.5); });
        const power = Math.sqrt(answer.reduce((s, v) => s + v * v, 0));
        const re = new Float64Array(size), im = new Float64Array(size), r = new Float64Array(size), q = new Float64Array(size);
        re.set(x); for (let i = 0; i < tail; i++) im[i] = answer[i] / power;
        fourier(re, im);
        // Both were done in one go: x in the real part, the hall in the other. The minus turns it back.
        for (let k = 0; k < size; k++) {
            const m = (size - k) % size, ar = (re[k] + re[m]) / 2, ai = (im[k] - im[m]) / 2, br = (im[k] + im[m]) / 2, bi = (re[m] - re[k]) / 2;
            r[k] = ar * br - ai * bi; q[k] = -(ar * bi + ai * br);
        }
        fourier(r, q);
        return Float32Array.from({ length: x.length }, (_, i) => r[i] / size);
    });
}
