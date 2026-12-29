// Packs the real heights and the main stream for the game, with the gorge (3.33 km east, 1.42 km south of the map corner) as centre.
// Run: node gorge_data.mjs       Output: Assets/_Project/Data/Land.bytes
// Layout (little endian): int columns, int rows, float cell, float west, float north, float base height,
//                         columns*rows floats (first row = north), int points, points * (float x, float z), upstream first
import fs from 'fs';
const maps = new URL('../../Documentation/Maps/', import.meta.url);
const src = fs.readFileSync(new URL('make_maps.mjs', maps), 'utf8');
const { N, H } = JSON.parse(fs.readFileSync(new URL('heights_5km.json', maps)));
const drainage = src.slice(src.indexOf('const Z = H.flat()'), src.indexOf('const pt ='));   // the same water rule as map 5
const { to, flow } = new Function('H', 'N', 'W', drainage + 'return { to, flow }')(H, N, N + 1);
const W = N + 1, CELL = 25, CX = 3330, CY = 1420, at = k => [(k % W) * CELL - CX, CY - ((k / W) | 0) * CELL];
let start = -1, best = 1e9;
for (let k = 0; k < W * W; k++) if (flow[k] > 2000) { const [x, z] = at(k), d = Math.abs(Math.hypot(x, z)); if (d < best) { best = d; start = k; } }
const up = k => { let b = -1; for (let q = 0; q < W * W; q++) if (to[q] === k && (b < 0 || flow[q] > flow[b])) b = q; return b; };
let line = [start]; while (Math.hypot(...at(line[0])) < 700) { const u = up(line[0]); if (u < 0) break; line.unshift(u); }
while (Math.hypot(...at(line.at(-1))) < 700 && to[line.at(-1)] >= 0) line.push(to[line.at(-1)]);
let p = line.map(at); for (let n = 0; n < 3; n++) { const o = [p[0]]; for (let i = 0; i + 1 < p.length; i++) { const [a, b] = [p[i], p[i + 1]]; o.push([a[0] * .75 + b[0] * .25, a[1] * .75 + b[1] * .25], [a[0] * .25 + b[0] * .75, a[1] * .25 + b[1] * .75]); } o.push(p.at(-1)); p = o; }
p = p.filter((_, i) => i % 3 === 0);
const base = Math.round(H[Math.round(CY / CELL)][Math.round(CX / CELL)]), buf = Buffer.alloc(24 + W * W * 4 + 4 + p.length * 8); let o = 0;
for (const v of [W, W]) o = buf.writeInt32LE(v, o); for (const v of [CELL, -CX, CY, base]) o = buf.writeFloatLE(v, o);
for (const r of H) for (const v of r) o = buf.writeFloatLE(v - base, o);
o = buf.writeInt32LE(p.length, o); for (const [x, z] of p) { o = buf.writeFloatLE(x, o); o = buf.writeFloatLE(z, o); }
const dir = new URL('../Assets/_Project/Data/', import.meta.url); fs.mkdirSync(dir, { recursive: true }); fs.writeFileSync(new URL('Land.bytes', dir), buf);
console.log('base', base, 'm; stream passes', best.toFixed(0), 'm from the centre;', p.length, 'points; heights along it', line.map(k => H.flat()[k]).join(' '));
for (let j = -4; j <= 4; j++) console.log(Array.from({ length: 9 }, (_, i) => (H[Math.round(CY / CELL) + j * 2][Math.round(CX / CELL) + (i - 4) * 2] - base).toFixed(0).padStart(5)).join(''));
console.log(line.map(at).filter(q => Math.hypot(...q) < 160).map(q => q.join(',')).join(' | '));
