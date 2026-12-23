const fs = require('fs'), path = require('path');
const [, , mode, ...args] = process.argv;

if (mode === 'theme') {
  // Follow the README's guide: paste its example below the first "[" of scenes.json
  const [readme, scenes] = args, read = f => fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n');
  const example = read(readme).match(/```json\n([\s\S]*?)```/)[1], file = read(scenes), at = file.indexOf('\n[\n') + 3;
  const made = file.slice(0, at) + example + file.slice(at);
  JSON.parse(made.replace(/^\/\/.*$/gm, ''));
  fs.writeFileSync(scenes, made);
} else (async () => {
  const sharp = require('sharp'), [rec, theme, docs, sheet] = args;
  const rounded = (w, h, r) => [{ input: Buffer.from(`<svg width="${w}" height="${h}"><rect width="${w}" height="${h}" rx="${r}"/></svg>`), blend: 'dest-in' }];
  const still = (from, name) => sharp(from).composite(rounded(1920, 1400, 32)).webp({ quality: 92 }).toFile(path.join(docs, name + '.webp'));
  await Promise.all([...['colour', 'light', 'settings', 'scenes', 'create', 'paint', 'pair'].map(n => still(path.join(rec, n + '.png'), n)), still(path.join(theme, 'scenes.png'), 'theme')]);

  const times = fs.readFileSync(path.join(rec, 'times.txt'), 'utf8').trim().split(/\r?\n/).map(Number);
  const names = fs.readdirSync(rec).filter(f => /^f\d+/.test(f)).sort(), frames = [];
  for (let i = 0; i < names.length; i += 16)
    frames.push(...await Promise.all(names.slice(i, i + 16).map(f => sharp(path.join(rec, f)).composite(rounded(1440, 1050, 24)).png({ compressionLevel: 1 }).toBuffer())));
  // Quality 94: lower settings show squares in the gradients
  const r = await sharp(frames, { join: { animated: true } }).webp({ quality: 94, effort: 4, smartSubsample: true, delay: names.map((_, i) => Math.max(20, times[i + 1] - times[i])), loop: 0 }).toFile(path.join(docs, 'demo.webp'));
  console.log(`demo.webp: ${(times.at(-1) / 1000).toFixed(1)} s, ${names.length} frames, ${(r.size / 1e6).toFixed(1)} MB`);

  const tiles = [...[.04, .2, .45, .62, .75, .9].map(k => frames[Math.floor(k * frames.length)]), path.join(rec, 'pair.png'), path.join(theme, 'scenes.png'), path.join(rec, 'create.png')];
  const small = await Promise.all(tiles.map(t => sharp(t).resize(500, 365).png().toBuffer()));
  await sharp({ create: { width: 1500, height: 1095, channels: 3, background: '#fff' } }).composite(small.map((input, i) => ({ input, left: i % 3 * 500, top: Math.floor(i / 3) * 365 }))).png().toFile(sheet);
})().catch(e => { console.error(e); process.exit(1); });
