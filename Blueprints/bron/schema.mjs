// Tekent het stroomschema: blokken in rijen, met pijlen die om alle blokken heen gaan.
import { esc, wide } from './tekening.mjs';

const f = n => (Math.round(n * 100) / 100).toString(), hits = (a, b) => a[0] < b[2] && b[0] < a[2] && a[1] < b[3] && b[1] < a[3];
const wrap = (text, size, room) => {
    const lines = [''];
    for (const word of text.split(' ')) { const next = lines.at(-1) ? `${lines.at(-1)} ${word}` : word; if (lines.at(-1) && wide(next, size) > room) lines.push(word); else lines[lines.length - 1] = next; }
    return lines;
};

// The longest way from start to the end is the backbone, read like a text; what hangs beside it goes in the row below.
function order(flow) {
    const nodes = new Map(flow.knopen.map(k => [k.id, k])), next = id => flow.pijlen.filter(p => p.van === id && nodes.has(p.naar)).map(p => p.naar);
    const start = flow.knopen.find(k => k.soort === 'start') ?? flow.knopen[0];
    let best = [], tries = 0;
    const score = list => list.reduce((s, id) => s + (nodes.get(id).soort === 'fout' ? 0.2 : 1), 0) + (nodes.get(list.at(-1)).soort === 'klaar' ? 100 : 0);
    const go = list => {
        if (++tries > 200000) return;
        if (!best.length || score(list) > score(best)) best = [...list];
        for (const n of next(list.at(-1))) if (!list.includes(n)) go([...list, n]);
    };
    go([start.id]);
    return { nodes, spine: best, rest: flow.knopen.map(k => k.id).filter(id => !best.includes(id)) };
}

function lay(flow, W, H, wideCount) {
    const { nodes, spine, rest } = order(flow), spots = new Map(), taken = new Set(), rows = Math.ceil(spine.length / wideCount);
    const near = id => flow.pijlen.flatMap(p => p.van === id ? [p.naar] : p.naar === id ? [p.van] : []);
    // The odd rows only exist when something hangs there.
    spine.forEach((id, i) => { const row = Math.floor(i / wideCount), c = i % wideCount; spots.set(id, [row % 2 ? wideCount - 1 - c : c, row * 2]); });
    for (const s of spots.values()) taken.add(s.join());
    for (const id of rest) {
        const friends = near(id).filter(n => spots.has(n)).map(n => spots.get(n)), at = friends[0] ?? [0, 0];
        let best = null;
        for (let r = 0; r <= rows * 2; r++) for (let c = 0; c < wideCount; c++) if (!taken.has(`${c},${r}`)) {
            const far = friends.reduce((s, q) => s + Math.abs(q[0] - c) + Math.abs(q[1] - r), 0) + (r < at[1] ? 0.4 : 0) + (r % 2 ? 0 : 0.2);
            if (!best || far < best[0]) best = [far, [c, r]];
        }
        spots.set(id, best[1]);
        taken.add(best[1].join());
    }
    const used = [...new Set([...spots.values()].map(s => s[1]))].sort((a, b) => a - b), cell = [W / wideCount, Math.min(34, H / used.length)], bw = Math.min(46, Math.max(26, cell[0] - 20.5)), size = 3.3;
    const boxes = new Map([...spots].map(([id, [c, r]]) => {
        const k = nodes.get(id), text = wrap(k.tekst, size, bw - (k.soort === 'keuze' ? 11 : 5)), bh = Math.max(9.5, text.length * 4 + 4.5);
        return [id, { k, text, x: (c + 0.5) * cell[0], y: (used.indexOf(r) + 0.5) * cell[1], w: bw, h: bh }];
    }));
    return { boxes, size, h: used.length * cell[1], high: cell[1] };
}

const Step = 1.5, D = [[0, -1], [1, 0], [0, 1], [-1, 0]];
// Shortest way over a grid, round the blocks; turning, crossing and running along another line cost extra.
function route(flow, boxes, W, H) {
    const nx = Math.floor(W / Step) + 1, ny = Math.floor(H / Step) + 1, blocked = new Uint8Array(nx * ny), busyH = new Uint8Array(nx * ny), busyV = new Uint8Array(nx * ny), used = new Set(), paths = [];
    for (const b of boxes.values()) for (let y = 0; y < ny; y++) for (let x = 0; x < nx; x++) if (Math.abs(x * Step - b.x) < b.w / 2 + 1.6 && Math.abs(y * Step - b.y) < b.h / 2 + 1.6) blocked[y * nx + x] = 1;
    // Where a line may touch a block: x and y on the grid, just outside it, and the direction out.
    const doors = b => {
        const list = [], up = Math.floor((b.y - b.h / 2 - 1.6) / Step), down = Math.ceil((b.y + b.h / 2 + 1.6) / Step), left = Math.floor((b.x - b.w / 2 - 1.6) / Step), right = Math.ceil((b.x + b.w / 2 + 1.6) / Step);
        for (const o of [0, -0.27, 0.27]) {
            const x = Math.round((b.x + o * b.w) / Step), y = Math.round((b.y + o * b.h) / Step), cost = o ? 2 : 0;
            list.push({ x, y: up, edge: [x * Step, b.y - b.h / 2], cost, dir: 0 }, { x, y: down, edge: [x * Step, b.y + b.h / 2], cost, dir: 2 });
            const inset = b.k.soort === 'keuze' ? 2.5 * Math.min(1, Math.abs(y * Step - b.y) / (b.h / 2)) : 0;
            list.push({ x: left, y, edge: [b.x - b.w / 2 + inset, y * Step], cost, dir: 3 }, { x: right, y, edge: [b.x + b.w / 2 - inset, y * Step], cost, dir: 1 });
        }
        return list.filter(d => d.x >= 0 && d.y >= 0 && d.x < nx && d.y < ny && !blocked[d.y * nx + d.x] && !used.has(`${d.x},${d.y}`));
    };
    const far = p => Math.hypot(boxes.get(p.van).x - boxes.get(p.naar).x, boxes.get(p.van).y - boxes.get(p.naar).y);
    for (const p of [...flow.pijlen].sort((a, b) => far(a) - far(b))) {
        const from = doors(boxes.get(p.van)), to = doors(boxes.get(p.naar)), cost = new Float64Array(nx * ny * 4).fill(Infinity), came = new Int32Array(nx * ny * 4).fill(-1), queue = [];
        const reach = (s, c, before) => { if (c < cost[s]) { cost[s] = c; came[s] = before; (queue[Math.floor(c)] ??= []).push(s); } };
        for (const d of from) reach((d.y * nx + d.x) * 4 + d.dir, d.cost, -1);
        const goal = new Map(to.map(d => [(d.y * nx + d.x) * 4 + (d.dir + 2) % 4, d]));
        let best = null;
        for (let q = 0; q < queue.length && !(best && q > best.c); q++) for (const s of queue[q] ?? []) {
            if (Math.floor(cost[s]) !== q) continue;
            if (goal.has(s) && (!best || cost[s] + goal.get(s).cost < best.c)) best = { c: cost[s] + goal.get(s).cost, s };
            const dir = s % 4, i = s >> 2, x = i % nx, y = (i - x) / nx;
            for (const n of [(dir + 1) % 4, (dir + 3) % 4]) reach(i * 4 + n, cost[s] + 6, s);
            const X = x + D[dir][0], Y = y + D[dir][1], j = Y * nx + X;
            if (X < 0 || Y < 0 || X >= nx || Y >= ny || blocked[j]) continue;
            const [along, over] = dir % 2 ? [busyH, busyV] : [busyV, busyH], beside = dir % 2 ? nx : 1;
            reach(j * 4 + dir, cost[s] + 1 + (along[j] ? 60 : 0) + (over[j] ? 8 : 0) + (along[j + beside] ? 5 : 0) + (along[j - beside] ? 5 : 0), s);
        }
        if (!best) throw new Error(`Geen weg voor de pijl ${p.van} naar ${p.naar}.`);
        const cells = [];
        for (let s = best.s; s >= 0; s = came[s]) { const i = s >> 2, x = i % nx, y = (i - x) / nx; cells.unshift([x, y]); (s % 2 ? busyH : busyV)[i] = 1; }
        const end = goal.get(best.s), begin = from.find(d => d.x === cells[0][0] && d.y === cells[0][1]);
        for (const d of [begin, end]) used.add(`${d.x},${d.y}`);
        const path = [begin.edge, ...cells.map(([x, y]) => [x * Step, y * Step]), end.edge].filter((q, i, l) => !i || Math.hypot(q[0] - l[i - 1][0], q[1] - l[i - 1][1]) > 0.01);
        const corners = path.filter((q, i) => !i || i === path.length - 1 || Math.abs((q[0] - path[i - 1][0]) * (path[i + 1][1] - q[1]) - (q[1] - path[i - 1][1]) * (path[i + 1][0] - q[0])) > 1e-6);
        paths.push({ p, corners, path });
    }
    let crossings = 0;
    paths.forEach((a, i) => paths.slice(i + 1).forEach(b => { crossings += a.path.filter(q => b.path.some(r => Math.hypot(q[0] - r[0], q[1] - r[1]) < 0.1)).length; }));
    return { paths, score: crossings * 4 + paths.reduce((s, q) => s + q.corners.length + q.path.length * 0.05, 0) };
}

export function schema(flow, W, H) {
    const ids = new Set(flow.knopen.map(k => k.id)), lost = flow.pijlen.filter(p => !ids.has(p.van) || !ids.has(p.naar));
    if (lost.length) throw new Error(`Pijl naar een blok dat er niet is: ${lost.map(p => `${p.van} naar ${p.naar}`).join(', ')}`);
    const { boxes, size, h, paths } = [2, 3, 4].map(n => lay(flow, W, H, n)).filter(l => l.high > 18.5).map(l => ({ ...l, ...route(flow, l.boxes, W, l.h) })).sort((a, b) => a.score - b.score)[0];
    const busy = [...boxes.values()].map(b => [b.x - b.w / 2 - 0.3, b.y - b.h / 2 - 0.3, b.x + b.w / 2 + 0.3, b.y + b.h / 2 + 0.3]), missed = [], small = 2.75;
    let lines = '', labels = '', blocks = '';
    for (const { p, corners, path } of paths) {
        const [a, b] = corners.slice(-2);
        lines += `<path class="lijn${boxes.get(p.naar).k.soort === 'fout' ? ' mis' : ''}" d="M${corners.map(c => c.map(f).join(' ')).join('L')}"/><path class="punt-pijl" transform="translate(${f(b[0])} ${f(b[1])}) rotate(${f(Math.atan2(b[1] - a[1], b[0] - a[0]) * 180 / Math.PI)})" d="M0 0L-2.4 1.2L-2.4 -1.2Z"/>`;
        if (!p.tekst) continue;
        // Close to where the line leaves, clear of blocks, other words and other lines.
        let spot = null;
        for (const room of [40, 22, 15, 11]) {
            const text = wrap(p.tekst, small, room), w = Math.max(...text.map(t => wide(t, small))) + 1.6, high = text.length * 3.2 + 0.9;
            const touches = (z, q, air) => z[0] > q[0] - air && z[0] < q[2] + air && z[1] > q[1] - air && z[1] < q[3] + air;
            for (let i = 1; i < path.length - 1; i++) for (const [dx, dy] of [[0, 0], [w / 2 + 0.5, 0], [-w / 2 - 0.5, 0], [0, -high / 2 - 0.5], [0, high / 2 + 0.5]]) {
                const c = [path[i][0] + dx, path[i][1] + dy], q = [c[0] - w / 2, c[1] - high / 2, c[0] + w / 2, c[1] + high / 2];
                if (q[0] < 0 || q[1] < 0 || q[2] > W || q[3] > h || busy.some(o => hits(o, q))) continue;
                const others = paths.filter(o => o.p !== p && o.path.some(z => touches(z, q, 0.4))).length, own = path.filter(z => touches(z, q, 0)).length / path.length;
                // Its arrow and most of the line stay in sight.
                const s = others * 200 + (path.slice(-4).some(z => touches(z, q, 0.4)) ? 60 : 0) + (own > 0.5 ? 40 : 0) + (!dx && !dy && corners.slice(1, -1).some(z => touches(z, q, 0.6)) ? 25 : 0) + i * 0.6 + text.length * 4 + (dx || dy ? 3 : 0);
                if (!spot || s < spot.s) spot = { s, c, q, text, others };
            }
        }
        if (!spot || spot.others) missed.push(`${p.van} naar ${p.naar}: ${p.tekst}`);
        if (!spot) continue;
        busy.push(spot.q);
        labels += `<rect class="wit" x="${f(spot.q[0])}" y="${f(spot.q[1])}" width="${f(spot.q[2] - spot.q[0])}" height="${f(spot.q[3] - spot.q[1])}"/>` + spot.text.map((t, i) => `<text class="bij" x="${f(spot.c[0])}" y="${f(spot.q[1] + 2.9 + i * 3.2)}" font-size="${small}" text-anchor="middle">${esc(t)}</text>`).join('');
    }
    for (const b of boxes.values()) {
        const [x0, y0, x1, y1] = [b.x - b.w / 2, b.y - b.h / 2, b.x + b.w / 2, b.y + b.h / 2], s = b.k.soort;
        blocks += s === 'keuze' ? `<path class="blok keuze" d="M${f(x0)} ${f(b.y)}L${f(x0 + 2.5)} ${f(y0)}L${f(x1 - 2.5)} ${f(y0)}L${f(x1)} ${f(b.y)}L${f(x1 - 2.5)} ${f(y1)}L${f(x0 + 2.5)} ${f(y1)}Z"/>`
            : `<rect class="blok ${s}" x="${f(x0)}" y="${f(y0)}" width="${f(b.w)}" height="${f(b.h)}" rx="${s === 'start' || s === 'klaar' ? f(b.h / 2) : 0.8}"/>`;
        blocks += b.text.map((t, i) => `<text class="in ${s}" x="${f(b.x)}" y="${f(b.y + 1.2 + (i - (b.text.length - 1) / 2) * 4)}" font-size="${size}" text-anchor="middle">${esc(t)}</text>`).join('');
    }
    return { svg: lines + labels + blocks, w: W, h, missed };
}
