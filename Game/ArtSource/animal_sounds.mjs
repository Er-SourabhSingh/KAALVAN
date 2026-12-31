// Cuts the voices of the village animals from CC0 recordings (sources: ASSET_INVENTORY.md, section 5).
// Run: node animal_sounds.mjs <folder for downloads>      Output: Assets/_Project/Audio/voice_*.ogg
import fs from 'fs';
import path from 'path';
import { execFileSync } from 'child_process';
import { fileURLToPath } from 'url';

const cache = process.argv[2], out = fileURLToPath(new URL('../Assets/_Project/Audio/', import.meta.url));
if (!cache) throw new Error('Give a folder for the downloads.');
fs.mkdirSync(cache, { recursive: true });
// name, number at BigSoundBank, kind of file, from second, length, speed (a slower one is deeper)
const cuts = [
  ['goat_1', '0279', 'ogg', 0, 1.1, 1], ['goat_2', '0280', 'ogg', 0, 1, 1], ['goat_3', '1380', 'flac', 0, 1.26, 1],
  ['hen_1', '0453', 'flac', 0, 3.2, 1], ['hen_2', '1039', 'flac', 0, 3.3, 1], ['hen_3', '1039', 'flac', 6.5, 3.4, 1],
  ['cock_1', '0440', 'ogg', 0, 2.2, 1], ['cock_2', '0441', 'flac', 4.25, 2, 1], ['cock_3', '0441', 'flac', 13.0, 2, 1],
  ['dog_1', '2954', 'flac', 2.4, 0.95, 1], ['dog_2', '2954', 'flac', 8.0, 0.9, 1], ['dog_3', '2954', 'flac', 11.7, 0.95, 1],
  ['cow_1', '2382', 'flac', 0.55, 1.95, 1], ['cow_2', '2383', 'flac', 0.45, 2.3, 1], ['cow_3', '2384', 'flac', 0.45, 2.1, 1],
  ['buffalo_1', '2382', 'flac', 0.55, 1.95, 0.74], ['buffalo_2', '2384', 'flac', 0.45, 2.1, 0.7]
];
for (const [name, number, kind, from, length, speed] of cuts) {
  const file = path.join(cache, `${number}.${kind}`), long = length / speed;
  if (!fs.existsSync(file)) execFileSync('curl', ['-sfL', '-m', '100', '-A', 'Mozilla/5.0', '-o', file, `https://bigsoundbank.com/UPLOAD/${kind}/${number}.${kind}`]);
  const shape = `aresample=44100,asetrate=${Math.round(44100 * speed)},aresample=44100,highpass=f=70`;
  const level = `afade=t=in:d=0.03,afade=t=out:st=${(long - 0.15).toFixed(2)}:d=0.15`;
  const loud = execFileSync(process.platform === 'win32' ? 'cmd' : 'sh', process.platform === 'win32' ? ['/c', `ffmpeg -ss ${from} -t ${length} -i "${file}" -ac 1 -af "${shape},volumedetect" -f null - 2>&1`] : ['-c', `ffmpeg -ss ${from} -t ${length} -i "${file}" -ac 1 -af "${shape},volumedetect" -f null - 2>&1`], { windowsVerbatimArguments: true }).toString();
  const gain = -1.5 - Number(/max_volume: (-?[\d.]+)/.exec(loud)[1]);
  execFileSync('ffmpeg', ['-y', '-v', 'error', '-ss', String(from), '-t', String(length), '-i', file, '-ac', '1', '-af', `${shape},volume=${gain.toFixed(1)}dB,${level}`, '-c:a', 'libvorbis', '-q:a', '4', path.join(out, `voice_${name}.ogg`)]);
  console.log(`voice_${name}`, long.toFixed(1) + ' s', gain.toFixed(1) + ' dB');
}
