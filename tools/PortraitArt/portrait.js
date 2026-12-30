// Draws the bonedog's pictures for the walls and makes a .glb model of each: a charcoal sketch, two portraits and the board on the front, all from
// one sheet. With a third word, rat, the swamp bar's rat instead. node tools/PortraitArt/portrait.js <fonts folder> <work folder> [rat], then tools/PortraitArt/build.sh does the rest (see there).
const { chromium } = require('playwright'), fs = require('fs'), path = require('path');
const fonts = path.resolve(process.argv[2]), out = path.resolve(process.argv[3]), dog = require('../dog.js'), rat = require('../rat.js'), swamp = process.argv[4] === 'rat';
const hand = 'data:font/woff2;base64,' + fs.readFileSync(`${fonts}/im-fell-english/package/files/im-fell-english-latin-400-normal.woff2`).toString('base64');

// Regions of the 1024 x 1024 sheet: x, y, width, height.
const at = { sketch: [0, 0, 508, 340], plain: [516, 0, 508, 340], framed: [0, 348, 508, 340], sign: [516, 348, 508, 280], wood: [0, 700, 1024, 90], gilt: [0, 800, 1024, 90] };
const box = ([x, y, w, h], body) => `<svg x="${x}" y="${y}" width="${w}" height="${h}" viewBox="0 0 ${w} ${h}">${body}</svg>`;
const planks = (id, w, h, colour, n) => `<rect width="${w}" height="${h}" fill="${colour}"/><rect width="${w}" height="${h}" filter="url(#${id})"/>`
  + [...Array(n - 1).keys()].map(i => `<path d="M0 ${(i + 1) * h / n}H${w}" stroke="#1c120a" stroke-width="5" opacity=".75"/><path d="M0 ${(i + 1) * h / n + 4}H${w}" stroke="#fff" stroke-width="1.5" opacity=".12"/>`).join('')
  + [...Array(n).keys()].map(i => [14, w - 14].map(x => `<circle cx="${x}" cy="${(i + .5) * h / n}" r="4" fill="#2a1b10"/>`).join('')).join('');
const put = (x, y, s, body) => `<g transform="translate(${x} ${y}) scale(${s})" stroke-linejoin="round" stroke-linecap="round">${body}</g>`;
// The painted dog, and the light on her back and the shade under her.
const colours = { ink: '#17100c', width: 1, coat: '#3d3833', skin: '#736b5f', bone: '#d3c9b1', tip: '#26221f', band: '#dccfae', stain: '#8c2f1c', eyes: '#d79a2b', dark: '#15100d' };
const painted = `${dog.draw(colours)}<clipPath id="in"><path d="${dog.coat}"/></clipPath><g clip-path="url(#in)"><path d="M60 76Q120 70 190 84V120H60z" fill="#0d0907" opacity=".45" filter="url(#soft)"/><path d="M60 40Q100 22 185 58L183 64Q110 34 62 48z" fill="#c9a878" opacity=".38" filter="url(#soft)"/></g>`;
// The painted rat, and the light on its back.
const paintedRat = `${rat.draw({ ink: '#14110d', width: 2.2, coat: '#5d5345', cup: '#8d6a38' })}<path d="M58 80Q66 58 88 50Q92 36 110 31Q128 29 138 38Q110 38 98 54Q74 62 66 84z" fill="#b9c08a" opacity=".3" filter="url(#soft)"/>`;
const ground = (w, h, sky, sand) => `<rect width="${w}" height="${h}" fill="url(#${sky})"/><path d="M0 ${h * .72}Q${w * .3} ${h * .64} ${w * .55} ${h * .72}T${w} ${h * .7}V${h}H0z" fill="${sand}"/><path d="M${w * .7} ${h * .7}l18 -46l10 8l12 -30l16 34l14 -8l16 44z" fill="#5b4632" opacity=".6"/>`;
// Standing water with reeds in it, where the dog has sand.
const water = (w, h, sky, pool) => `<rect width="${w}" height="${h}" fill="url(#${sky})"/><path d="M0 ${h * .74}H${w}V${h}H0z" fill="${pool}"/>`
  + [...Array(16).keys()].map(i => { const x = i < 8 ? 8 + i * 11 : w - 90 + (i - 8) * 11, y = h * (.3 + .06 * (i * 7 % 5)); return `<path d="M${x} ${h * .84}Q${x + 2} ${h * .6} ${x + (i % 3 - 1) * 9} ${y}" stroke="#2c3420" stroke-width="3.5" fill="none"/><path d="M${x + (i % 3 - 1) * 9} ${y}v26" stroke="#4d3520" stroke-width="8" stroke-linecap="round"/>`; }).join('');
const back = (w, h, sky, sand) => swamp ? water(w, h, sky === 'day' ? 'mist' : 'mire', sky === 'day' ? '#4c5638' : '#26301f') : ground(w, h, sky, sand);
// Which of the two is drawn: with chalk, in paint and on the board.
const chalked = swamp ? put(56, 24, 1.95, rat.draw({ ink: '#17110d', width: 2, coat: '#fff' })) : put(56, 20, 1.95, dog.draw({ ink: '#17110d', width: 2, coat: '#fff', skin: '#fff', bone: '#fff', tip: 'none', band: '#fff' }));
const subject = y => swamp ? put(66, y + 14, 1.85, paintedRat) : put(66, y, 1.85, painted);
// Pale lines where the rat's are on the board, dark ones where they are on the rat.
const signed = swamp ? put(120, -4, 1.4, `${rat.draw({ ink: '#c9cf9c', width: 2.6 })}<clipPath id="on"><path d="${rat.shape}"/></clipPath><g clip-path="url(#on)">${rat.draw({ ink: '#2c2a1c', width: 2.4, coat: '#c9cf9c', cup: '#b98a42' })}</g>`)
  : put(120, -4, 1.4, dog.draw({ ink: '#3f2c1d', width: 1.2, coat: '#d9c08a', skin: '#d9c08a', bone: '#d9c08a', tip: '#3f2c1d', band: '#a83a22' }));
const [paint, plank, called] = swamp ? ['#c9cf9c', '#33362a', 'The Drowned Rat'] : ['#d9c08a', '#3f2c1d', 'The Three-Legged Bonedog'];
const sheet = `<svg width="1024" height="1024" xmlns="http://www.w3.org/2000/svg"><defs>
  <filter id="grain" x="0" y="0" width="100%" height="100%"><feTurbulence type="fractalNoise" baseFrequency=".006 .13" numOctaves="4" seed="7"/><feColorMatrix values="0 0 0 0 .09 0 0 0 0 .05 0 0 0 0 .02 1.8 .8 0 0 -1.05"/></filter>
  <filter id="chalk" x="-5%" y="-5%" width="110%" height="110%"><feTurbulence type="fractalNoise" baseFrequency=".5" numOctaves="3" seed="3" result="n"/><feDisplacementMap in="SourceGraphic" in2="n" scale="3" result="d"/><feColorMatrix in="n" values="0 0 0 0 0 0 0 0 0 0 0 0 0 0 0 0 3.4 0 0 -1.1"/><feComposite in="d" operator="in"/></filter>
  <filter id="brush" x="0" y="0" width="100%" height="100%"><feTurbulence type="fractalNoise" baseFrequency=".03 .05" numOctaves="3" seed="9"/><feDisplacementMap in="SourceGraphic" scale="9"/></filter>
  <filter id="canvas" x="0" y="0" width="100%" height="100%"><feTurbulence type="fractalNoise" baseFrequency=".35" numOctaves="2" seed="2"/><feColorMatrix values="0 0 0 0 .1 0 0 0 0 .06 0 0 0 0 .02 0 1.6 0 0 -.72"/></filter>
  <filter id="soft"><feGaussianBlur stdDeviation="4"/></filter>
  <linearGradient id="hide" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#c39a68"/><stop offset=".6" stop-color="#8d6540"/><stop offset="1" stop-color="#5a3c26"/></linearGradient>
  <linearGradient id="dusk" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#3a3430"/><stop offset=".6" stop-color="#9a5b32"/><stop offset="1" stop-color="#d59a52"/></linearGradient>
  <linearGradient id="day" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#8f8a70"/><stop offset="1" stop-color="#c8b285"/></linearGradient>
  <linearGradient id="mist" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#7d8468"/><stop offset="1" stop-color="#b3b58c"/></linearGradient>
  <linearGradient id="mire" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#232a22"/><stop offset=".6" stop-color="#56683f"/><stop offset="1" stop-color="#a3a45c"/></linearGradient>
  <linearGradient id="gold" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#6f5120"/><stop offset=".25" stop-color="#d2a950"/><stop offset=".5" stop-color="#8a662a"/><stop offset=".75" stop-color="#c79c45"/><stop offset="1" stop-color="#5c4219"/></linearGradient></defs>
  <rect width="1024" height="1024" fill="#4a3421"/>
  ${box(at.sketch, planks('grain', 508, 340, '#8a6a47', 3) + `<g filter="url(#chalk)" style="mix-blend-mode:multiply">${chalked}</g>`)}
  ${box(at.plain, `<g filter="url(#brush)">${back(508, 340, 'day', '#a58757')}${subject(32)}</g><rect width="508" height="340" filter="url(#canvas)"/>`)}
  ${box(at.framed, `<g filter="url(#brush)">${back(508, 340, 'dusk', '#7a5230')}</g>${subject(28)}<rect width="508" height="340" filter="url(#canvas)" opacity=".8"/><path d="M0 0H508V340H0z" fill="none" stroke="#120a05" stroke-width="26" opacity=".35" filter="url(#soft)"/>`)}
  ${box(at.sign, planks('grain', 508, 280, plank, 3) + signed
    + `<text x="254" y="252" text-anchor="middle" font-family="hand" font-size="${swamp ? 46 : 37}" fill="${paint}">${called}</text>`)}
  ${box(at.wood, planks('grain', 1024, 90, '#5b4029', 1))}${box(at.gilt, '<rect width="1024" height="90" fill="url(#gold)"/><rect width="1024" height="90" filter="url(#grain)" opacity=".5"/>')}</svg>`;

// A box standing on y 0 from x to x + w, its front face showing region `face` of the sheet and the rest the strip `edge`; in tenths of a metre.
const uv = ([x, y, w, h]) => [[x, y + h], [x + w, y + h], [x + w, y], [x, y]].map(([a, b]) => [a / 1024, b / 1024]);
function block(m, x, y, z, w, h, d, face, edge) {
  const p = (i, j, k) => [x + i * w, y + j * h, z + k * d], f = (n, quad, map) => {
    const from = m.p.length / 3;
    quad.forEach((q, i) => (m.p.push(...q), m.n.push(...n), m.t.push(...map[i])));
    m.i.push(from, from + 1, from + 2, from, from + 2, from + 3);
  };
  f([0, 0, 1], [p(0, 0, 1), p(1, 0, 1), p(1, 1, 1), p(0, 1, 1)], uv(face));
  f([0, 0, -1], [p(1, 0, 0), p(0, 0, 0), p(0, 1, 0), p(1, 1, 0)], uv(edge));
  f([1, 0, 0], [p(1, 0, 1), p(1, 0, 0), p(1, 1, 0), p(1, 1, 1)], uv(edge));
  f([-1, 0, 0], [p(0, 0, 0), p(0, 0, 1), p(0, 1, 1), p(0, 1, 0)], uv(edge));
  f([0, 1, 0], [p(0, 1, 1), p(1, 1, 1), p(1, 1, 0), p(0, 1, 0)], uv(edge));
  f([0, -1, 0], [p(0, 0, 0), p(1, 0, 0), p(1, 0, 1), p(0, 0, 1)], uv(edge));
}
const models = {
  sketch: m => block(m, -9, 0, 0, 18, 12, .5, at.sketch, at.wood),
  portrait: m => {
    block(m, -11, .4, .2, 22, 14.7, .6, at.plain, at.wood);
    for (const [x, y, w, h] of [[-12, 0, 24, 1], [-12, 14.5, 24, 1], [-12, 1, 1, 13.5], [11, 1, 1, 13.5]]) block(m, x, y, 0, w, h, 1.2, at.wood, at.wood);
  },
  framed: m => {
    block(m, -13, 1.5, .2, 26, 17.4, .6, at.framed, at.gilt);
    for (const [x, y, w, h] of [[-15, 0, 30, 2], [-15, 18.4, 30, 2], [-15, 2, 2, 16.4], [13, 2, 2, 16.4]]) block(m, x, y, 0, w, h, 2, at.gilt, at.gilt);
    for (const [x, y] of [[-15.5, -.5], [12.5, -.5], [-15.5, 17.9], [12.5, 17.9]]) block(m, x, y + .5, 0, 3, 3, 2.5, [at.gilt[0], at.gilt[1], 90, 90], at.gilt);
  },
  board: m => block(m, -17, 0, 0, 34, 18.7, 1, at.sign, at.wood),
};

function glb(m, png) {
  const f = a => Buffer.from(new Float32Array(a).buffer), parts = [f(m.p), f(m.n), f(m.t), Buffer.from(new Uint32Array(m.i).buffer), png];
  const views = [];
  let offset = 0;
  const bin = Buffer.concat(parts.map(b => { views.push({ buffer: 0, byteOffset: offset, byteLength: b.length }); const pad = (4 - b.length % 4) % 4; offset += b.length + pad; return Buffer.concat([b, Buffer.alloc(pad)]); }));
  const n = m.p.length / 3, axis = k => m.p.filter((_, i) => i % 3 === k);
  const json = { asset: { version: '2.0' }, scene: 0, scenes: [{ nodes: [0] }], nodes: [{ mesh: 0 }], buffers: [{ byteLength: bin.length }], bufferViews: views,
    accessors: [{ bufferView: 0, componentType: 5126, count: n, type: 'VEC3', min: [0, 1, 2].map(k => Math.min(...axis(k))), max: [0, 1, 2].map(k => Math.max(...axis(k))) },
      { bufferView: 1, componentType: 5126, count: n, type: 'VEC3' }, { bufferView: 2, componentType: 5126, count: n, type: 'VEC2' }, { bufferView: 3, componentType: 5125, count: m.i.length, type: 'SCALAR' }],
    images: [{ bufferView: 4, mimeType: 'image/png' }], textures: [{ source: 0 }], materials: [{ name: 'dog', pbrMetallicRoughness: { baseColorTexture: { index: 0 }, metallicFactor: 0, roughnessFactor: 0.6 } }],   // under 0.63 the game's dust never settles on them
    meshes: [{ primitives: [{ attributes: { POSITION: 0, NORMAL: 1, TEXCOORD_0: 2 }, indices: 3, material: 0 }] }] };
  let text = JSON.stringify(json);
  text += ' '.repeat((4 - Buffer.byteLength(text) % 4) % 4);
  const head = (length, kind) => { const b = Buffer.alloc(8); b.writeUInt32LE(length, 0); b.write(kind, 4, 'latin1'); return b; };
  const start = Buffer.alloc(12);
  start.write('glTF', 0); start.writeUInt32LE(2, 4); start.writeUInt32LE(28 + Buffer.byteLength(text) + bin.length, 8);
  return Buffer.concat([start, head(Buffer.byteLength(text), 'JSON'), Buffer.from(text), head(bin.length, 'BIN\0'), bin]);
}

(async () => {
  fs.mkdirSync(out, { recursive: true });
  const browser = await chromium.launch(), page = await browser.newPage({ viewport: { width: 1024, height: 1024 } });
  await page.setContent(`<style>@font-face{font-family:hand;src:url(${hand})}*{margin:0}</style>${sheet}`);
  await page.evaluate(() => document.fonts.ready);
  const png = await page.screenshot({ path: `${out}/sheet.png` });
  await browser.close();
  for (const [name, make] of Object.entries(models)) {
    const m = { p: [], n: [], t: [], i: [] };
    make(m);
    fs.writeFileSync(`${out}/${name}.glb`, glb(m, png));
    // glTF is in metres, and the models above in the game's tenths: the height puts that right.
    const heights = m.p.filter((_, i) => i % 3 === 1);
    fs.writeFileSync(`${out}/${name}.json`, JSON.stringify({ height: (Math.max(...heights) - Math.min(...heights)) / 10, textureSize: 1024, research: 'none' }));
  }
})();
