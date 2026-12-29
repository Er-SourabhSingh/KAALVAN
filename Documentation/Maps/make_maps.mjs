// Draws the nine 5 x 5 km planning maps. Run: node make_maps.mjs
// Heights: AWS Terrain Tiles (SRTM and others). Village points: OpenStreetMap contributors, ODbL.
import fs from 'fs';
const { N, H } = JSON.parse(fs.readFileSync(new URL('heights_5km.json', import.meta.url)));
const S = 160, M = 46, P = 5 * S, step = 5 / N, W = N + 1;
const X = x => M + x * S, Y = y => M + y * S;
const h = (x, y) => H[Math.min(N, Math.max(0, Math.round(y / step)))][Math.min(N, Math.max(0, Math.round(x / step)))];
const slope = (x, y) => { const d = .05, a = (h(x + d, y) - h(x - d, y)) / 100, b = (h(x, y + d) - h(x, y - d)) / 100; return { deg: Math.atan(Math.hypot(a, b)) * 57.3, north: b > 0 }; };
// --- drainage (fill, then follow water down)
const Z = H.flat(), F = Z.map(() => Infinity), to = new Int32Array(Z.length).fill(-1), order = [], done = new Uint8Array(Z.length), heap = [];
const push = (v, k) => { heap.push([v, k]); let c = heap.length - 1; while (c) { const p = (c - 1) >> 1; if (heap[p][0] <= heap[c][0]) break; [heap[p], heap[c]] = [heap[c], heap[p]]; c = p; } };
const pop = () => { const t = heap[0], l = heap.pop(); if (heap.length) { heap[0] = l; let c = 0; for (;;) { let a = 2 * c + 1; if (a >= heap.length) break; if (a + 1 < heap.length && heap[a + 1][0] < heap[a][0]) a++; if (heap[a][0] >= heap[c][0]) break; [heap[a], heap[c]] = [heap[c], heap[a]]; c = a; } } return t; };
for (let k = 0; k < Z.length; k++) { const i = k % W, j = (k / W) | 0; if (!i || !j || i === N || j === N) { F[k] = Z[k]; push(Z[k], k); } }
while (heap.length) { const [v, k] = pop(); if (done[k]) continue; done[k] = 1; order.push(k); const i = k % W, j = (k / W) | 0; for (let a = -1; a < 2; a++) for (let b = -1; b < 2; b++) { const x = i + a, y = j + b, q = y * W + x; if (x < 0 || y < 0 || x > N || y > N || F[q] !== Infinity) continue; F[q] = Math.max(Z[q], v + 1e-4); to[q] = k; push(F[q], q); } }
const flow = new Float32Array(Z.length).fill(1); for (let q = order.length - 1; q >= 0; q--) if (to[order[q]] >= 0) flow[to[order[q]]] += flow[order[q]];
const pt = k => `${X((k % W) * step).toFixed(0)},${Y(((k / W) | 0) * step).toFixed(0)}`;
const water = (lo, hi) => { let d = ''; for (let k = 0; k < Z.length; k++) if (flow[k] >= lo && flow[k] < hi && to[k] >= 0) d += `M${pt(k)}L${pt(to[k])}`; return d; };
const streams = `<path d="${water(400, 2000)}" class="s1"/><path d="${water(2000, 1e9)}" class="s2"/>`;
// --- contours
const contour = L => { let d = ''; for (let j = 0; j < N; j += 2) for (let i = 0; i < N; i += 2) { const c = [[i, j], [i + 2, j], [i + 2, j + 2], [i, j + 2]], v = c.map(([a, b]) => H[b][a] - L), p = []; for (let e = 0; e < 4; e++) { const f = (e + 1) % 4; if (v[e] < 0 !== v[f] < 0) { const t = v[e] / (v[e] - v[f]); p.push(`${X((c[e][0] + (c[f][0] - c[e][0]) * t) * step).toFixed(0)},${Y((c[e][1] + (c[f][1] - c[e][1]) * t) * step).toFixed(0)}`); } } for (let q = 0; q + 1 < p.length; q += 2) d += `M${p[q]}L${p[q + 1]}`; } return d; };
let thin = '', thick = ''; for (let L = 1300; L <= 1950; L += 25) (L % 100 ? thin += contour(L) : thick += contour(L));
const contours = `<path d="${thin}" class="c1"/><path d="${thick}" class="c2"/>`;
// --- places. kind: R real point, H hypothesis from sources, F reconstructed
const PL = [['Champawat', .47, 3.35, 'R'], ['Chouki', 2.41, 3.05, 'R'], ['Pungar (last victim\'s village?)', 2.97, 3.01, 'H'], ['Bordoli', 3.91, 2.46, 'R'], ['Dudpokra tea garden, bungalow', 3.9, 4.6, 'H'], ['Upper hamlet', 1.45, .75, 'F']];
const LM = [['Old fort, Tahsil', .42, 3.28, 'H'], ['Rock-cut temples', .55, 3.42, 'H'], ['Dak bungalow', .7, 3.2, 'H'], ['Spring', 3.7, 4.45, 'H'], ['Oaks: the girl taken', 3.12, 2.85, 'H'], ['Rock pinnacle', 3.22, 2.2, 'F'], ['Pool', 3.2, 1.86, 'F'], ['Rock wilderness', 3.02, 1.75, 'F'], ['Blasted pine', 2.95, 1.2, 'F'], ['Gorge and last rock', 3.33, 1.42, 'H']];
const near = (x, y, r) => PL.some(p => Math.hypot(p[1] - x, p[2] - y) < r);
const cover = (x, y) => { const s = slope(x, y), z = h(x, y); if (Math.hypot(x - 3.9, y - 4.6) < .3) return 'tea'; if (near(x, y, .42) && s.deg < 19) return 'field'; if (s.deg > 33) return 'rock'; if (!s.north && s.deg > 21) return 'grass'; if (s.north || z > 1720) return 'oak'; return 'pine'; };
const COL = { oak: '#4d7a4a', pine: '#91ad62', grass: '#d9cf8a', field: '#ead9b0', rock: '#a9a49b', tea: '#6fb58a' }, DEN = { oak: '#24592c', pine: '#76a35a', grass: '#dfe3b4', field: '#f4efdc', rock: '#cfcac0', tea: '#a5cfa6' };
const cells = f => { let o = ''; for (let j = 0; j < 50; j++) for (let i = 0; i < 50; i++) o += `<rect x="${X(i * .1)}" y="${Y(j * .1)}" width="16.4" height="16.4" fill="${f(i * .1 + .05, j * .1 + .05)}"/>`; return o; };
const ramp = z => { const t = Math.min(1, Math.max(0, (z - 1320) / 600)), a = [[92, 145, 110], [214, 208, 150], [150, 110, 80]], q = t * 2, i = Math.min(1, q | 0), f = q - i; return `rgb(${a[i].map((v, k) => Math.round(v + (a[i + 1][k] - v) * f))})`; };
const mark = (L, side = 1) => L.map(([n, x, y, k]) => `<circle cx="${X(x)}" cy="${Y(y)}" r="6" class="m${k}"/><text x="${X(x) + (x > 3.6 ? -10 : 10)}" y="${Y(y) + 5}" text-anchor="${x > 3.6 ? 'end' : 'start'}" class="t">${n}</text>`).join('');
const line = (p, c) => `<polyline points="${p.map(([x, y]) => `${X(x)},${Y(y)}`).join(' ')}" class="${c}"/>`;
const zone = (n, x, y, rx, ry, c) => `<ellipse cx="${X(x)}" cy="${Y(y)}" rx="${rx * S}" ry="${ry * S}" fill="${c}" fill-opacity=".35" stroke="${c}" stroke-width="2"/><text x="${X(x)}" y="${Y(y) + 4}" text-anchor="middle" class="t">${n}</text>`;
const road = line([[0, 3.0], [.3, 3.15], [.55, 3.3], [1.1, 3.35], [1.7, 3.1], [2.41, 3.05], [2.97, 3.01]], 'road') + line([[.55, 3.3], [.5, 2.6], [.75, 1.7], [1.2, .9], [1.3, 0]], 'road') + line([[.55, 3.3], [.8, 4.1], [1.0, 5]], 'road');
const paths = line([[1.1, 3.35], [1.9, 3.9], [2.8, 4.3], [3.9, 4.6]], 'path') + line([[3.9, 4.6], [3.5, 3.8], [2.97, 3.01]], 'path') + line([[2.97, 3.01], [3.4, 2.75], [3.91, 2.46]], 'path') + line([[1.2, .9], [2, 1.05], [2.95, 1.2]], 'path') + line([[2.41, 3.05], [2.2, 2.2], [2.0, 1.05]], 'path');
const trail = line([[3.12, 2.85], [3.2, 2.55], [3.25, 2.3], [3.22, 2.2], [3.2, 1.86], [3.02, 1.75]], 'trail');
const legend = L => L.map(([c, n], i) => `<rect x="${M + i * 132}" y="${P + M + 34}" width="14" height="14" fill="${c}" stroke="#444"/><text x="${M + 19 + i * 132}" y="${P + M + 46}" class="t">${n}</text>`).join('');
const KEY = [['#1d4ed8', 'real map point'], ['#d97706', 'hypothesis'], ['#b91c1c', 'reconstructed']];
const page = (file, title, body, key) => { let g = ''; for (let i = 0; i <= 10; i++) g += `<path d="M${X(i / 2)},${Y(0)}V${Y(5)}M${X(0)},${Y(i / 2)}H${X(5)}" class="g"/>`; for (let i = 0; i < 10; i++) g += `<text x="${X(i / 2 + .25)}" y="${M - 6}" text-anchor="middle" class="t">${'ABCDEFGHIJ'[i]}</text><text x="${M - 9}" y="${Y(i / 2 + .25) + 5}" text-anchor="end" class="t">${i + 1}</text>`;
  fs.writeFileSync(new URL(file, import.meta.url), `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${P + 2 * M} ${P + 2 * M + 16}" font-family="Segoe UI,Arial,sans-serif"><style>.t{font-size:13px;fill:#111;paint-order:stroke;stroke:#fff;stroke-width:3px}.g{stroke:#000;stroke-opacity:.22;stroke-width:1}.c1{stroke:#6b4a2b;stroke-opacity:.35;fill:none;stroke-width:.7}.c2{stroke:#6b4a2b;stroke-opacity:.8;fill:none;stroke-width:1.3}.s1{stroke:#2b7bbb;fill:none;stroke-width:1.4}.s2{stroke:#1259a0;fill:none;stroke-width:3.4}.road{stroke:#7a3b12;stroke-width:4;fill:none}.path{stroke:#7a3b12;stroke-width:2.4;stroke-dasharray:7 5;fill:none}.trail{stroke:#c1121f;stroke-width:3;stroke-dasharray:3 5;fill:none}.mR{fill:#1d4ed8;stroke:#fff}.mH{fill:#d97706;stroke:#fff}.mF{fill:#b91c1c;stroke:#fff}</style><rect width="100%" height="100%" fill="#fff"/><text x="${M}" y="20" font-size="17" font-weight="600">${title}</text><text x="${X(5)}" y="20" text-anchor="end" font-size="12">North is up. One square = 500 m</text>${body}${g}${legend(key)}</svg>`); };
const cov = cells((x, y) => COL[cover(x, y)]), hyp = cells((x, y) => ramp(h(x, y))), pale = cells((x, y) => ramp(h(x, y)) .replace('rgb', 'rgba').replace(')', ',.35)'));
const CK = Object.entries(COL).map(([n, c]) => [c, n]);
page('01_world.svg', '1. World map', cov + contours + streams + road + paths + mark(PL), CK);
page('02_elevation.svg', '2. Terrain elevation (contours 25 m)', hyp + contours + streams, [[ramp(1320), '1320 m'], [ramp(1620), '1620 m'], [ramp(1920), '1920 m']]);
page('03_forest_density.svg', '3. Forest density', cells((x, y) => DEN[cover(x, y)]) + contours + streams, [['#24592c', 'dense oak'], ['#76a35a', 'open pine'], ['#dfe3b4', 'grass'], ['#f4efdc', 'fields'], ['#cfcac0', 'rock']]);
page('04_villages.svg', '4. Villages', pale + contours + streams + road + paths + mark(PL), KEY);
page('05_water.svg', '5. Streams and rivers', pale + contours + streams + mark([['Bungalow spring', 3.7, 4.45, 'H'], ['Pool', 3.2, 1.86, 'F'], ['Gorge', 3.33, 1.42, 'H']]), KEY);
page('06_wildlife.svg', '6. Wildlife habitat', cov + streams + zone('Ghooral: steep grass', 4.4, 1.1, .5, .42, '#b45309') + zone('Ghooral', .55, .55, .42, .35, '#b45309') + zone('Tigress cover', 3.1, 2.0, .5, .42, '#b91c1c') + zone('Sambar, wild pig, bear: oak', 1.3, 2.1, .75, .4, '#1d4ed8') + zone('Sambar, barking deer', 2.9, 4.1, .55, .35, '#1d4ed8') + zone('Leopard: near villages', 1.3, 3.9, .6, .4, '#7c3aed') + zone('Langur, kalij', 4.4, 3.4, .42, .4, '#047857'), CK);
page('07_missions.svg', '7. Missions inside this map', pale + contours + streams + road + paths + trail + mark([['M08 arrival', .1, 3.0, 'F'], ['M08, M12 Champawat', .5, 3.35, 'H'], ['M09 bungalow', 3.9, 4.6, 'H'], ['M09 spring', 3.68, 4.35, 'H'], ['M10 starts', 3.12, 2.85, 'H'], ['M10 pool', 3.2, 1.86, 'F'], ['M11 beaters\' ridge', 2.6, 2.45, 'F'], ['M11 last stand', 3.33, 1.42, 'H']]), KEY);
page('08_historical.svg', '8. Historical and story places', pale + contours + streams + road + trail + mark(LM), KEY);
page('09_navigation.svg', '9. Player navigation', cells((x, y) => { const d = slope(x, y).deg; return d < 18 ? '#dcebd0' : d < 33 ? '#f3dfa2' : '#e08e79'; }) + streams + road + paths + mark(PL), [['#dcebd0', 'walk freely'], ['#f3dfa2', 'slow, tiring'], ['#e08e79', 'too steep']]);
for (const [n, x, y] of [...PL, ...LM]) console.log(n.padEnd(34), 'ABCDEFGHIJ'[Math.min(9, x * 2 | 0)] + (1 + (y * 2 | 0)), Math.round(h(x, y)) + ' m');
const c = {}; for (let j = 0; j < 50; j++) for (let i = 0; i < 50; i++) { const k = cover(i * .1 + .05, j * .1 + .05); c[k] = (c[k] || 0) + 1 / 25; } console.log(c);
