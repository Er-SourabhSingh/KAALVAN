// Makes the game's sounds from CC0 recordings (sources: ASSET_INVENTORY.md, section 5) and from calculation.
// Run: node sounds.mjs <folder for downloads>      Output: Assets/_Project/Audio/*.ogg
// Needs ffmpeg. Downloads each source once; the sources themselves are not kept in Git.
import fs from 'fs';
import path from 'path';
import { execFileSync } from 'child_process';
import { fileURLToPath } from 'url';

const cache = process.argv[2];
if (!cache) throw new Error('Give a folder for the downloads.');
fs.mkdirSync(cache, { recursive: true });
const out = fileURLToPath(new URL('../Assets/_Project/Audio/', import.meta.url));
fs.mkdirSync(out, { recursive: true });
const R = 44100, TAU = Math.PI * 2;

let seed = 1907;
const rnd = (a = 0, b = 1) => { seed = (seed * 1664525 + 1013904223) >>> 0; return a + (b - a) * seed / 4294967296; };
const ff = (args, input) => execFileSync('ffmpeg', ['-y', '-v', 'error', ...args], { input, maxBuffer: 1 << 30 });

function source(number, kind = 'flac') {
  const file = path.join(cache, `${number}.${kind}`);
  if (!fs.existsSync(file) || fs.statSync(file).size < 25000)
    execFileSync('curl', ['-sfL', '-m', '100', '-A', 'Mozilla/5.0', '-o', file, `https://bigsoundbank.com/UPLOAD/${kind}/${number}.${kind}`]);
  return file;
}
/** Reads a recording as one or two rows of samples. */
function read(file, { from = 0, length, filter = 'anull', channels = 1 } = {}) {
  const raw = ff(['-ss', String(from), ...(length ? ['-t', String(length)] : []), '-i', file, '-af', filter, '-ac', String(channels), '-ar', String(R), '-f', 'f32le', '-']);
  const all = new Float32Array(raw.buffer.slice(raw.byteOffset, raw.byteOffset + (raw.length & ~3)));
  return Array.from({ length: channels }, (_, c) => Float32Array.from({ length: all.length / channels | 0 }, (_, i) => all[i * channels + c]));
}
function write(name, rows, peak = 0.9) {
  let top = 1e-6;
  for (const r of rows) for (const v of r) top = Math.max(top, Math.abs(v));
  const n = rows[0].length, all = new Float32Array(n * rows.length);
  for (let i = 0; i < n; i++) for (let c = 0; c < rows.length; c++) all[i * rows.length + c] = rows[c][i] * peak / top;
  ff(['-f', 'f32le', '-ar', String(R), '-ac', String(rows.length), '-i', '-', '-c:a', 'libvorbis', '-q:a', '5', path.join(out, name + '.ogg')], Buffer.from(all.buffer));
  console.log(name, (n / R).toFixed(1) + ' s');
}
/** The end is mixed into the start with equal power, so the loop has no seam. */
function loop(rows, seconds) {
  const k = seconds * R | 0;
  return rows.map(r => { const n = r.length - k, o = r.slice(0, n); for (let i = 0; i < k; i++) { const t = i / k * Math.PI / 2; o[i] = r[i] * Math.sin(t) + r[n + i] * Math.cos(t); } return o; });
}
function fade(r, a = 0.003, b = 0.05) {
  const n = r.length, x = a * R | 0, y = b * R | 0;
  for (let i = 0; i < x && i < n; i++) r[i] *= i / x;
  for (let i = 0; i < y && i < n; i++) r[n - 1 - i] *= i / y;
  return r;
}
function add(to, from, at, gain = 1) { const s = at * R | 0; for (let i = 0; i < from.length; i++) to[(s + i) % to.length] += from[i] * gain; }
function level(r, i, w) { let s = 0; for (let k = Math.max(0, i); k < Math.min(r.length, i + w); k++) s += r[k] * r[k]; return Math.sqrt(s / w); }
/** Finds single events: places where the loudness jumps, at least `gap` seconds apart. */
function events(r, gap, count) {
  const w = R / 100 | 0, loud = []; for (let i = 0; i + w < r.length; i += w) loud.push(level(r, i, w));
  const g = Math.round(gap * 100), found = [];
  for (let i = 0; i < loud.length; i++) { let top = true; for (let k = Math.max(0, i - g); k <= Math.min(loud.length - 1, i + g); k++) if (loud[k] > loud[i]) { top = false; break; } if (top) found.push([loud[i], i * w]); }
  // Neither the loudest (the accidents) nor the weakest: those in the middle sound most alike.
  found.sort((a, b) => b[0] - a[0]);
  const skip = Math.min(3, Math.max(0, found.length - count));
  return found.slice(skip, skip + count).map(f => f[1]);
}
function low(r, hz) { const a = 1 - Math.exp(-TAU * hz / R), o = new Float32Array(r.length); let y = 0; for (let i = 0; i < r.length; i++) o[i] = y += a * (r[i] - y); return o; }
/** Echoes from the sides of the gorge: each one later, weaker and duller. */
function gorge(r, seconds, strength, times) {
  const o = new Float32Array(r.length + seconds * R | 0); o.set(r);
  times.forEach((t, k) => { let e = low(low(r, 2600 / (k + 1.4)), 3000 / (k + 1.4)); for (let i = 0; i < e.length; i++) { const at = i + (t * R | 0); if (at < o.length) o[at] += e[i] * strength * Math.pow(0.68, k); } });
  // The long roll after the echoes.
  const tail = low(low(Float32Array.from({ length: seconds * R | 0 }, () => rnd(-1, 1)), 420), 500);
  let y = 0; for (let i = 0; i < o.length; i++) { y = Math.max(Math.abs(r[i] || 0), y * (1 - 1.9 / R)); if (tail[i]) o[i] += tail[i] * y * strength * 2.2 * Math.min(1, i / (0.15 * R)); }
  return fade(o, 0.0005, 0.8);
}

// ---------------------------------------------------------------- the forest
write('forest_wind', loop(read(source('1450'), { from: 60, length: 46, channels: 2, filter: 'highpass=f=90,lowpass=f=5200,acompressor=threshold=-24dB:ratio=3:attack=200:release=1500' }), 5), 0.7);
write('stream', loop(read(source('2754'), { from: 40, length: 34, filter: 'highpass=f=120' }), 4), 0.7);
write('cicadas', loop(read(source('3002'), { from: 1, length: 45, channels: 2, filter: 'highpass=f=1500,lowpass=f=9000' }), 5), 0.6);

// ---------------------------------------------------------------- the player
const leaves = read(source('2889'), { filter: 'highpass=f=70' })[0];
events(leaves, 0.32, 8).forEach((at, i) => write('step_leaves_' + (i + 1), [fade(leaves.slice(Math.max(0, at - 0.10 * R), at + 0.26 * R), 0.03, 0.1)], 0.8));
const twigs = read(source('1301'), { filter: 'highpass=f=150' })[0];
events(twigs, 0.5, 4).forEach((at, i) => write('twig_' + (i + 1), [fade(twigs.slice(Math.max(0, at - 0.02 * R), at + 0.3 * R), 0.005, 0.15)], 0.8));
const pack = path.join(cache, 'fantozzi');
if (!fs.existsSync(pack)) throw new Error('Unpack https://opengameart.org/content/fantozzis-footsteps-grasssand-stone (Fantozzi-footsteps.7z) and put its .ogg files in ' + pack);
['L1', 'R1', 'L2', 'R2', 'L3', 'R3'].forEach((n, i) => {
  write('step_soil_' + (i + 1), [fade(read(path.join(pack, `Fantozzi-Sand${n}.ogg`), { filter: 'lowpass=f=3800' })[0])], 0.7);
  write('step_rock_' + (i + 1), [fade(read(path.join(pack, `Fantozzi-Stone${n}.ogg`))[0])], 0.7);
});
write('breath_calm', loop(read(source('2195'), { from: 6, length: 27, filter: 'highpass=f=150,lowpass=f=6000' }), 2), 0.5);
write('breath_hard', loop(read(source('1103'), { from: 1, length: 21, filter: 'highpass=f=120' }), 1.5), 0.8);

// ---------------------------------------------------------------- the tigress: a cat's voice, slowed until the chest is that of a tiger
function deep(number, kind, from, length, slow) {
  const r = read(source(number, kind), { from, length, filter: `asetrate=${Math.round(48000 * slow)},aresample=48000,lowpass=f=2600` })[0];
  const o = new Float32Array(r.length); let env = 0, turn = 0;
  for (let i = 0; i < r.length; i++) {
    env += (Math.abs(r[i]) - env) * 0.0008;
    turn += (31 + 7 * Math.sin(i / R * 2.1)) / R;                      // the rattle of the throat, about 30 pulses a second
    const pulse = Math.pow(0.5 + 0.5 * Math.cos(TAU * turn), 3);
    o[i] = r[i] * (0.55 + 0.6 * pulse) + env * 1.6 * pulse * Math.sin(TAU * 74 * i / R) + env * 0.5 * rnd(-1, 1) * pulse;
  }
  return fade(low(o, 1900), 0.08, 0.35);
}
const purr = events(read(source('0658', 'ogg'))[0], 2.2, 4).map(at => at / R).sort((a, b) => a - b);
purr.forEach((at, i) => write('tigress_growl_' + (i + 1), [deep('0658', 'ogg', Math.max(0, at - 0.6), 1.5, 0.46)], 0.85));
['1881', '1883'].forEach((n, i) => write('tigress_roar_' + (i + 1), [gorge(deep(n, 'flac', 0, 1.3, i ? 0.40 : 0.45), 1.6, 0.16, [0.24, 0.41, 0.63])], 0.95));

// ---------------------------------------------------------------- guns
function shot(name, bang, body, echo) {
  const n = R * 0.9 | 0, o = new Float32Array(n);
  for (let i = 0; i < n; i++) {
    const t = i / R;                                                     // a heavy bullet: pressure first, then the recording
    o[i] = (bang[i] || 0) * 0.9 + Math.sin(TAU * (body * t + 26 * (1 - Math.exp(-t * 24)) / 24)) * Math.exp(-t * 15) * Math.min(1, t / 0.001) * 0.75;
    o[i] = Math.tanh(o[i] * 1.7);
  }
  write(name, [gorge(o, 3.6, echo, [0.33, 0.58, 0.97, 1.5])], 0.98);
}
const from = r => { let i = 0; while (Math.abs(r[i]) < 0.12) i++; return r.slice(Math.max(0, i - 40)); };
shot('shot_rifle', from(read(source('0397', 'ogg'))[0]), 47, 0.34);
shot('shot_shotgun', from(read(source('2853'))[0]), 62, 0.26);
/** Small parts of steel: a few tones that die quickly. */
const metal = (tones, seconds, die) => fade(Float32Array.from({ length: seconds * R | 0 }, (_, i) => tones.reduce((s, f, k) => s + Math.sin(TAU * f * i / R) * Math.exp(-i / R * die * (1 + k * 0.5)), 0) + rnd(-1, 1) * Math.exp(-i / R * 160)), 0.0005, 0.02);
write('gun_empty', [metal([2150, 3420, 5130], 0.16, 70)], 0.6);
const load = new Float32Array(R * 2.4 | 0);
add(load, metal([950, 1720, 2900], 0.25, 34), 0.05); add(load, metal([3100, 4700], 0.1, 60), 0.75, 0.35); add(load, metal([2900, 4500], 0.1, 60), 1.15, 0.35); add(load, metal([700, 1350, 2500], 0.3, 28), 1.75, 1.2);
write('gun_load', [load], 0.7);

// ---------------------------------------------------------------- the beat: 298 men far up the ridge, with drums, pots and shouts
const men = [new Float32Array(R * 30), new Float32Array(R * 30)], tom = from(read(source('2340'))[0]).slice(0, R * 0.8 | 0);
const both = (r, at, g, side) => { add(men[0], r, at, g * (1 - side)); add(men[1], r, at + 0.004, g * side); };
for (let d = 0; d < 7; d++) {
  const side = rnd(0.1, 0.9), step = 60 / rnd(96, 150), sound = low(tom, rnd(500, 1100)), g = rnd(0.25, 0.7);
  for (let t = rnd(0, 1); t < 30; t += step * (rnd() < 0.25 ? 0.5 : 1)) both(sound, t + rnd(-0.012, 0.012), g * rnd(0.5, 1), side);
}
for (let p = 0; p < 5; p++) {
  const f = rnd(420, 900), side = rnd(0.1, 0.9), pot = low(metal([f, f * 2.31, f * 3.87], 0.35, 16), 2600), step = rnd(0.28, 0.5);
  for (let t = rnd(0, 1); t < 30; t += step) if (rnd() < 0.8) both(pot, t + rnd(-0.03, 0.03), rnd(0.02, 0.06), side);
}
for (let s = 0; s < 170; s++) {                                          // far shouts: only vowels carry this far
  const n = rnd(0.35, 0.9) * R | 0, f0 = rnd(150, 290), v = [[700, 1150], [480, 900], [560, 1750]][rnd(0, 3) | 0], o = new Float32Array(n), st = [0, 0, 0, 0]; let turn = rnd();
  for (let i = 0; i < n; i++) {
    const t = i / n; turn += f0 * (1 + 0.28 * Math.sin(Math.PI * Math.min(1, t * 1.4)) + rnd(-0.02, 0.02)) / R;
    const saw = (turn % 1) * 2 - 1 + rnd(-0.3, 0.3);
    v.forEach((hz, k) => { const f = 2 * Math.sin(Math.PI * hz / R); st[k * 2] += f * st[k * 2 + 1]; st[k * 2 + 1] += f * (saw - st[k * 2] - st[k * 2 + 1] / 6); o[i] += st[k * 2 + 1] * (k ? 0.6 : 1); });
    o[i] *= Math.sin(Math.PI * Math.pow(t, 0.6));
  }
  both(low(o, 1800), rnd(0, 30), rnd(0.03, 0.10), rnd(0.05, 0.95));
}
// Echo inside the loop, so the end still meets the start.
for (const r of men) { const dry = low(r, 1300); for (const [t, g] of [[0.31, 0.35], [0.55, 0.25], [0.9, 0.16], [1.4, 0.1]]) add(r, dry, t, g); }
write('beat_far', men.map(r => low(r, 3200)), 0.8);
const old = low(from(read(source('2854'))[0]), 900);
write('shot_far', [gorge(old, 3, 0.5, [0.4, 0.75, 1.2])], 0.6);
