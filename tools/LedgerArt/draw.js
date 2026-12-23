// Draws the ledger's pictures into RustAndRum/items/ledger: the book, the bar's drawing in layers, the icons and the letters.
// node tools/LedgerArt/draw.js <fonts folder>, with Playwright's Chromium. The fonts folder holds the npm packages
// @fontsource/im-fell-english and @fontsource/nothing-you-could-do (both SIL Open Font License), unpacked by name.
const { chromium } = require('playwright'), fs = require('fs'), path = require('path');
const fonts = path.resolve(process.argv[2]), out = path.resolve(__dirname, '../../RustAndRum/items/ledger');
const file = (name, face) => 'data:font/woff2;base64,' + fs.readFileSync(`${fonts}/${name}/package/files/${name}-latin-400-${face}.woff2`).toString('base64');
const faces = { roman: file('im-fell-english', 'normal'), italic: file('im-fell-english', 'italic'), hand: file('nothing-you-could-do', 'normal') };
const css = Object.entries(faces).map(([n, f]) => `@font-face{font-family:${n};src:url(${f})}`).join('');
const paper = '#b89f72', ink = '#2b2018', red = '#8a2a1c';

// The same torn edges and stains every time.
let seed = 11;
const rnd = (a, b) => { seed = (seed * 1103515245 + 12345) % 2147483648; return a + (b - a) * seed / 2147483648; };

function torn(w, h, left) {
  const p = [];
  for (let x = 0; x <= w; x += 24) p.push([x, rnd(0, 3)]);
  if (!left) for (let y = 14; y < h - 10; y += 18) p.push([w - rnd(0, 9) - (y > 300 && y < 340 ? 16 : 0), y]);
  for (let x = w; x >= 0; x -= 20) p.push([x, h - rnd(0, 10)]);
  if (left) for (let y = h - 14; y > 10; y -= 18) p.push([rnd(0, 9) + (y > 470 && y < 510 ? 22 : 0), y]);
  return 'polygon(' + p.map(([x, y]) => `${x.toFixed(1)}px ${y.toFixed(1)}px`).join(',') + ')';
}

const ring = (x, y, r, o, turn) => `<g transform="rotate(${turn} ${x} ${y})" filter="url(#wobble)" fill="none" stroke="#5b3312">
  <circle cx="${x}" cy="${y}" r="${r}" stroke-width="5" opacity="${o}" stroke-dasharray="${r * 4.6} ${r * .5}"/>
  <circle cx="${x}" cy="${y}" r="${r - 5}" stroke-width="1.6" opacity="${o * .7}"/></g>`;
const drips = list => list.map(([x, y, r]) => `<ellipse cx="${x}" cy="${y}" rx="${r}" ry="${r * .86}" fill="#4a2508" opacity=".34" filter="url(#wobble)"/>`).join('');
const wobble = '<filter id="wobble" x="-5%" y="-5%" width="110%" height="110%"><feTurbulence baseFrequency=".035" numOctaves="2" seed="4"/><feDisplacementMap in="SourceGraphic" scale="3.2"/></filter>';
const grime = (n, stains, specks, marks) => `<svg width="582" height="734" style="position:absolute;left:0;top:0;mix-blend-mode:multiply"><defs>${wobble}
  <filter id="stain${n}" x="0" y="0" width="100%" height="100%"><feTurbulence type="fractalNoise" baseFrequency=".007 .009" numOctaves="5" seed="${stains}"/><feColorMatrix values="0 0 0 0 .29 0 0 0 0 .15 0 0 0 0 .05 2.3 1.1 0 0 -2"/></filter>
  <filter id="speck${n}" x="0" y="0" width="100%" height="100%"><feTurbulence type="fractalNoise" baseFrequency=".5" numOctaves="2" seed="${specks}"/><feColorMatrix values="0 0 0 0 .2 0 0 0 0 .1 0 0 0 0 .04 0 3 0 0 -1.95"/></filter></defs>
  <rect width="582" height="734" filter="url(#stain${n})"/><rect width="582" height="734" filter="url(#speck${n})" opacity=".7"/>${marks}</svg>`;

const page = (left, extra) => `<div style="position:absolute;top:14px;left:${left ? 16 : 600}px;width:582px;height:734px;background:${paper};clip-path:${torn(582, 734, left)}">
  <div style="position:absolute;inset:0;background:repeating-linear-gradient(#0000 0 33px,#8a6f4a2e 33px 34px)"></div>
  <div style="position:absolute;inset:0;box-shadow:inset ${left ? -46 : 46}px 0 46px -30px #5a40248a"></div>${extra}</div>`;
const book = `<div style="position:relative;width:1200px;height:762px;background:#33241a;box-shadow:inset 0 0 0 5px #221710">
  ${page(true, grime(1, 5, 3, ring(452, 640, 54, .55, 40) + ring(505, 600, 40, .3, 200) + drips([[380, 690, 7], [396, 704, 4], [366, 676, 3], [120, 40, 5]])))}
  ${page(false, grime(2, 23, 8, ring(500, 64, 50, .5, 120) + drips([[70, 650, 9], [92, 664, 4], [58, 672, 5], [300, 700, 4]])))}</div>`;

// The bar's drawing: 514 x 330, every layer the same size so that they lie on each other.
const stool = (x, y) => `<path transform="translate(${x} ${y})" d="M-13 -34h26v6h-26zM-9 -28L-13 0M9 -28L13 0M-11 -12H11"/>`;
const lamp = (x, y, l) => `<path d="M${x} ${y}v${l}m-9 14l3 -14h12l3 14zm3 0v10h12v-10m-6 10v3"/><path d="M${x - 24} ${y + l + 30}l-8 8M${x + 24} ${y + l + 30}l8 8M${x} ${y + l + 36}v9" stroke-width="1.4"/>`;
const bottle = (x, y, h = 20) => `<path d="M${x - 4} ${y}v-${h - 7}l2 -3v-5h4v5l2 3v${h - 7}z"/>`;
const keg = (x, y) => `<path d="M${x - 19} ${y}q-7 -22 0 -44h38q7 22 0 44zM${x - 22} ${y - 12}h44M${x - 22} ${y - 32}h44"/>`;
const table = (x, y) => `<path d="M${x - 34} ${y - 42}h68v6h-68zM${x} ${y - 36}V${y}M${x - 16} ${y}h32"/>`;
const junk = '<path d="M4 54h54"/><path d="M10 54V24h22V54zM10 33h22M10 45h22M10 24l5 -6h12l5 6"/><path d="M34 54l8 -26l7 3l-7 23zM44 54l12 -10"/>';
const sign = '<path d="M8 8h44M14 8v10M46 8v10M8 18h44v24H8zM22 23h13v14H22zM35 26h5v8h-5z"/>';

function shack() {
  let roof = '';
  for (let x = 24; x < 490; x += 15) roof += `M${x} ${(63 + (x - 8) * 70 / 486).toFixed(0)}v12`;
  const front = [326, 348, 370, 392, 414, 436].map(x => `M${x} 271V312`).join('');
  return `<path d="M22 78V312H480V146" fill="none"/><path d="M4 52L498 124V136L4 64z"/><path d="${roof}M30 96v60M30 176v30M472 160v60M472 240v40" stroke-width="1.2"/><path d="M-6 312H508"/>
    <path d="M400 224h70M400 190h70"/>${[410, 424, 446, 460].map(x => bottle(x, 224)).join('')}${bottle(416, 190)}${bottle(440, 190, 24)}
    <path d="M341 262v-18q2 -14 22 -16q21 2 23 16v18z"/><path d="M352 214q0 -13 11 -13t11 13q0 13 -11 13t-11 -13zM354 218q2 14 9 16q8 -2 9 -16"/>
    <path d="M304 271V312H460V271z"/><path d="${front}" stroke-width="1.2"/><path d="M296 262h172v9H296z"/>${stool(318, 312)}${stool(364, 312)}${stool(410, 312)}
    <path d="M40 312V206h54V312M84 260h5"/><path d="M46 222h42M46 240h42M46 280h42" stroke-width="1"/>`;
}
const layers = {
  junk: `<g transform="translate(148 239) scale(1.35)">${junk}</g>`,
  lamps: lamp(190, 92, 34) + lamp(310, 110, 26),
  table: table(190, 312) + stool(136, 312) + stool(246, 312),
  sign: `<g transform="translate(37 158)">${sign}</g>`,
  barrels: `<g transform="translate(279 312) scale(.62)">${keg(0, 0)}</g>`,
};
const icons = { junk, lamps: lamp(30, 2, 6), table: `<g transform="translate(30 54) scale(.84)">${table(0, 0)}</g>`, sign, barrels: keg(30, 54) };
const draw = (body, box, w, h, colour, dash) => `<svg width="${w}" height="${h}" viewBox="${box}" style="display:block" fill="${dash ? 'none' : paper + '99'}" stroke="${colour}"
  stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" ${dash ? 'stroke-dasharray="7 6"' : ''}><defs>${wobble}</defs><g filter="url(#wobble)">${body}</g></svg>`;

(async () => {
  const browser = await chromium.launch();
  const shot = async (name, html, w, h, scale, options = {}) => {
    const p = await browser.newPage({ viewport: { width: w, height: h }, deviceScaleFactor: scale });
    await p.setContent(`<style>${css}*{margin:0}body{background:none}</style>${html}`);
    await p.screenshot({ path: `${out}/${name}`, omitBackground: true, ...options });
    await p.close();
  };
  await shot('book-stained.jpg', book, 1200, 762, 1.7, { type: 'jpeg', quality: 88, omitBackground: false });
  const scene = (body, colour, dash) => draw(body, '-6 0 514 330', 514, 330, colour, dash);
  await shot('bar-shack.png', scene(shack(), ink), 514, 330, 2);
  for (const [id, body] of Object.entries(layers)) {
    await shot(`bar-${id}.png`, scene(body, ink), 514, 330, 2);
    await shot(`bar-${id}-next.png`, scene(body, red, true), 514, 330, 2);
  }
  for (const [id, body] of Object.entries(icons)) await shot(`icon-${id}.png`, draw(body, '0 0 60 60', 60, 60, ink), 60, 60, 3);

  // The letters: white, so that the ledger can tint them, with a table of where each one is.
  const p = await browser.newPage();
  await p.setContent(`<style>${css}</style>` + Object.keys(faces).map(f => `<p style="font-family:${f}">x</p>`).join(''));
  const sheet = await p.evaluate(async faces => {
    await document.fonts.ready;
    const text = [...Array(95).keys()].map(i => String.fromCharCode(32 + i)).join('') + '\u00a3\u00e9\u2013\u2019';
    const sizes = [32, 64], pad = 3, width = 2048, canvas = document.createElement('canvas'), c = canvas.getContext('2d', { willReadFrequently: true });
    const lay = drawing => {
      const rows = [];
      let x = pad, y = pad, tall = 0;
      for (const face of faces) for (const size of sizes) for (const letter of text) {
        c.font = `${size}px ${face}`;
        const m = c.measureText(letter), l = Math.ceil(m.actualBoundingBoxLeft), r = Math.ceil(m.actualBoundingBoxRight);
        const a = Math.ceil(m.actualBoundingBoxAscent), d = Math.ceil(m.actualBoundingBoxDescent), w = Math.max(1, l + r), h = Math.max(1, a + d);
        if (x + w + pad > width) (x = pad, y += tall + pad, tall = 0);
        if (drawing) (c.fillStyle = '#fff', c.fillText(letter, x + l, y + a));
        rows.push([face, size, letter.codePointAt(0), x, y, w, h, -l, -a, Math.round(m.width * 100) / 100].join(' '));
        x += w + pad; tall = Math.max(tall, h);
      }
      return [rows, y + tall + pad];
    };
    const [, height] = lay(false);
    canvas.width = width; canvas.height = height;
    const [rows] = lay(true);
    return { rows, height, png: canvas.toDataURL('image/png').split(',')[1] };
  }, Object.keys(faces));
  fs.writeFileSync(`${out}/letters.png`, Buffer.from(sheet.png, 'base64'));
  fs.writeFileSync(`${out}/letters.txt`, '# face size character x y width height left top advance, in pixels of letters.png; left and top from the pen on the baseline\n' + sheet.rows.join('\n') + '\n');
  await browser.close();
})();
