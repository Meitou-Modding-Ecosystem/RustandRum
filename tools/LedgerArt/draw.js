// Draws the ledger's pictures into ThreeLeggedBonedog/items/ledger: the book, the bar's drawing in layers, the icons and the letters.
// node tools/LedgerArt/draw.js <fonts folder> [only the books whose name starts so, such as rat], with Playwright's Chromium. The fonts folder holds the npm packages
// @fontsource/im-fell-english and @fontsource/nothing-you-could-do (both SIL Open Font License), unpacked by name.
const { chromium } = require('playwright'), fs = require('fs'), path = require('path'), dog = require('../dog.js'), rat = require('../rat.js');
const fonts = path.resolve(process.argv[2]), out = path.resolve(__dirname, '../../ThreeLeggedBonedog/items/ledger');
const file = (name, face) => 'data:font/woff2;base64,' + fs.readFileSync(`${fonts}/${name}/package/files/${name}-latin-400-${face}.woff2`).toString('base64');
const faces = { roman: file('im-fell-english', 'normal'), italic: file('im-fell-english', 'italic'), hand: file('nothing-you-could-do', 'normal') };
const css = Object.entries(faces).map(([n, f]) => `@font-face{font-family:${n};src:url(${f})}`).join('');
const ink = '#2b2018', red = '#8a2a1c';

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

const drips = list => list.map(([x, y, r]) => `<ellipse cx="${x}" cy="${y}" rx="${r}" ry="${r * .86}" fill="#4a2508" opacity=".34" filter="url(#wobble)"/>`).join('');
const wobble = '<filter id="wobble" x="-5%" y="-5%" width="110%" height="110%"><feTurbulence baseFrequency=".035" numOctaves="2" seed="4"/><feDisplacementMap in="SourceGraphic" scale="3.2"/></filter>';
const grime = (n, stains, specks, marks) => `<svg width="582" height="734" style="position:absolute;left:0;top:0;mix-blend-mode:multiply"><defs>${wobble}
  <filter id="stain${n}" x="0" y="0" width="100%" height="100%"><feTurbulence type="fractalNoise" baseFrequency=".007 .009" numOctaves="5" seed="${stains}"/><feColorMatrix values="0 0 0 0 .29 0 0 0 0 .15 0 0 0 0 .05 2.3 1.1 0 0 -2"/></filter>
  <filter id="speck${n}" x="0" y="0" width="100%" height="100%"><feTurbulence type="fractalNoise" baseFrequency=".5" numOctaves="2" seed="${specks}"/><feColorMatrix values="0 0 0 0 .2 0 0 0 0 .1 0 0 0 0 .04 0 3 0 0 -1.95"/></filter></defs>
  <rect width="582" height="734" filter="url(#stain${n})"/><rect width="582" height="734" filter="url(#speck${n})" opacity=".7"/>${marks}</svg>`;

const page = (left, paper, cut, extra) => `<div style="position:absolute;top:14px;left:${left ? 16 : 600}px;width:582px;height:734px;background:${paper};${cut ? `clip-path:${torn(582, 734, left)}` : ''}">
  <div style="position:absolute;inset:0;background:repeating-linear-gradient(#0000 0 33px,#8a6f4a2e 33px 34px)"></div>
  <div style="position:absolute;inset:0;box-shadow:inset ${left ? -46 : 46}px 0 46px -30px #5a40248a"></div>${extra}</div>`;
// The swamp's paper: tidemarks where the water has stood in it, and mould along its edges.
const tide = (y, up, strong) => `<path d="M-8 ${y}Q60 ${y - up} 120 ${y - 4}T250 ${y - up * .6}T390 ${y + 5}T590 ${y - up}V746H-8z" fill="#4d5a2e" opacity="${strong * .5}"/><path d="M-8 ${y}Q60 ${y - up} 120 ${y - 4}T250 ${y - up * .6}T390 ${y + 5}T590 ${y - up}" fill="none" stroke="#3b3f1c" stroke-width="3" opacity="${strong * 2.4}"/>`;
const damp = (n, seed, marks, mould) => `<svg width="582" height="734" style="position:absolute;left:0;top:0;mix-blend-mode:multiply"><defs>${wobble}
  <filter id="mould${n}" x="0" y="0" width="100%" height="100%"><feTurbulence type="fractalNoise" baseFrequency=".013 .016" numOctaves="5" seed="${seed}"/><feColorMatrix values="0 0 0 0 .13 0 0 0 0 .21 0 0 0 0 .08 2.6 0 0 0 -1.42"/></filter>
  <filter id="spots${n}" x="0" y="0" width="100%" height="100%"><feTurbulence type="fractalNoise" baseFrequency=".11" numOctaves="3" seed="${seed + 3}"/><feColorMatrix values="0 0 0 0 .08 0 0 0 0 .13 0 0 0 0 .06 0 5 0 0 -3.35"/></filter></defs>
  <g filter="url(#wobble)">${marks}</g><rect width="582" height="734" filter="url(#mould${n})" opacity="${mould}"/><rect width="582" height="734" filter="url(#spots${n})" opacity="${mould * .8}"/></svg>`;
// Reeds at the foot of a page, on its outer side.
const reeds = (left, strong) => `<svg width="582" height="734" style="position:absolute;left:0;top:0;opacity:${strong}"><g ${left ? '' : 'transform="translate(582 0) scale(-1 1)"'} fill="none" stroke="#2f3a1c" stroke-width="2.4" stroke-linecap="round">
  <path d="M14 734Q18 650 10 584M26 734Q30 668 38 612M38 734Q38 690 54 650M8 734Q2 690 4 640M50 734Q56 706 74 688"/><path d="M10 584v-22M38 612l3 -20M54 650l6 -16" stroke-width="8"/><path d="M10 562v-12M41 592l2 -10"/><path d="M20 734Q30 690 16 660M32 734Q48 700 66 712" stroke-width="1.6"/></g></svg>`;
const cover = (colour, edge, pages) => `<div style="position:relative;width:1200px;height:762px;background:${colour};box-shadow:inset 0 0 0 5px ${edge}">${pages}</div>`;
// Brass on the four corners of the leather, held by a rivet each, and along the spine's ends.
const corner = (x, y, turn) => `<g transform="translate(${x} ${y}) rotate(${turn})"><path d="M0 0H58Q54 12 40 14Q18 18 14 40Q12 54 0 58z" fill="url(#brass)" stroke="#5c3f12" stroke-width="1.5"/>
  <path d="M5 5H46Q40 9 32 10Q14 14 10 32Q9 40 5 46z" fill="none" stroke="#f3dc98" stroke-width="1" opacity=".7"/><circle cx="13" cy="13" r="3.4" fill="#7d5a1e" stroke="#f0d78e" stroke-width="1"/></g>`;
const brass = `<svg width="1200" height="762" style="position:absolute;left:0;top:0"><defs><linearGradient id="brass" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#d8b55e"/><stop offset=".5" stop-color="#a87f33"/><stop offset="1" stop-color="#7d5a1e"/></linearGradient></defs>
  ${corner(0, 0, 0)}${corner(1200, 0, 90)}${corner(1200, 762, 180)}${corner(0, 762, 270)}<path d="M578 0h42v11h-42zM578 751h42v11h-42z" fill="url(#brass)" stroke="#5c3f12"/></svg>`;
// The swamp's covers: hide laced up its spine with rope, oilcloth with a seam, and green scale with corners of copper gone green.
const rope = (() => { let d = ''; for (let y = 6; y < 762; y += 26) d += `<path d="M584 ${y}q16 3 32 14" stroke="#1c1710" stroke-width="11"/><path d="M584 ${y}q16 3 32 14" stroke="#8d7a4c" stroke-width="7.5"/><path d="M590 ${y - 1}l4 7M600 ${y + 3}l4 7M609 ${y + 8}l3 7" stroke="#4b3f22" stroke-width="1.6"/>`; return `<svg width="1200" height="762" style="position:absolute;left:0;top:0"><g fill="none" stroke-linecap="round">${d}</g></svg>`; })();
const seam = `<svg width="1200" height="762" style="position:absolute;left:0;top:0"><rect x="7" y="6" width="1186" height="750" rx="4" fill="none" stroke="#c9bf8a" stroke-width="2.4" stroke-dasharray="11 8"/></svg>`;
const scales = (() => { let d = ''; for (let y = -6, k = 0; y < 780; y += 11, k++) for (let x = k % 2 * 11 - 6; x < 1210; x += 22) d += `M${x} ${y}q11 15 22 0`; return `<svg width="1200" height="762" style="position:absolute;left:0;top:0"><path d="${d}" fill="none" stroke="#0f1d12" stroke-width="2.4"/><path d="${d}" transform="translate(0 -2.4)" fill="none" stroke="#5d7a4e" stroke-width="1" opacity=".7"/></svg>`; })();
const copper = brass.replaceAll('id="brass"', 'id="copper"').replaceAll('url(#brass)', 'url(#copper)').replace('#d8b55e', '#7fae97').replace(/#a87f[0-9a-f]{2}/, '#4f8571').replaceAll('#5c3f12', '#1f3a2e').replaceAll('#f3dc98', '#c4e3cf').replaceAll('#7d5a1e', '#8a5a34').replaceAll('#f0d78e', '#d9a676');
// The books, one folder each: the paper's colour also fills the drawings, so that what is behind something stays behind it.
const books = {
  stained: { paper: '#b89f72', html: cover('#33241a', '#221710',
    page(true, '#b89f72', true, grime(1, 5, 3, drips([[380, 690, 7], [396, 704, 4], [366, 676, 3], [120, 40, 5]])))
    + page(false, '#b89f72', true, grime(2, 23, 8, drips([[70, 650, 9], [92, 664, 4], [58, 672, 5], [300, 700, 4]])))) },
  tidy: { paper: '#d9c7a0', html: cover('#4a2c1c', '#3a2115', page(true, '#d9c7a0', false, '') + page(false, '#d9c7a0', false, '')) },
  leather: { paper: '#e6d8b6', html: cover('#6e211b', '#4a130f', page(true, '#e6d8b6', false, '') + page(false, '#e6d8b6', false, '') + brass) },
  'rat/stained': { paper: '#aba67c', html: cover('#262a1c', '#15180f',
    page(true, '#aba67c', true, damp(3, 9, tide(610, 26, .16) + tide(664, 14, .2), .3) + reeds(true, .55)) + page(false, '#aba67c', true, damp(4, 31, tide(628, 20, .16) + tide(682, 18, .2), .3) + reeds(false, .55)) + rope) },
  'rat/tidy': { paper: '#cdc9a3', html: cover('#2b4038', '#182821',
    seam + page(true, '#cdc9a3', false, damp(5, 9, tide(690, 14, .1), .28) + reeds(true, .42)) + page(false, '#cdc9a3', false, damp(6, 31, tide(700, 12, .1), .28) + reeds(false, .42))) },
  'rat/leather': { paper: '#dfdcb8', html: cover('#26432c', '#13251a', scales + page(true, '#dfdcb8', false, reeds(true, .5)) + page(false, '#dfdcb8', false, reeds(false, .5)) + copper) },
};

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
  return `<path d="M22 78V312H480V146" fill="none"/><path d="M4 52L498 124V136L4 64z"/><path d="${roof}M30 96v60M30 176v30M472 160v60M472 240v40" stroke-width="1.2"/>
    <path d="M400 224h70M400 190h70"/>${[410, 424, 446, 460].map(x => bottle(x, 224)).join('')}${bottle(416, 190)}${bottle(440, 190, 24)}
    <path d="M40 312V206h54V312M84 260h5"/><path d="M46 222h42M46 240h42M46 280h42" stroke-width="1"/>`;
}
const stools = [318, 364, 410].map(x => stool(x, 312)).join('');
const front = [326, 348, 370, 392, 414, 436].map(x => `M${x} 271V312`).join('');
const post = (x, y, h) => `<path d="M${x} ${y}V${y - h}M${x} ${y - h}h14v6M${x - 8} ${y}h16"/><path d="M${x + 8} ${y - h + 6}h12l3 13h-18z"/><path d="M${x + 14} ${y - h + 25}v8M${x + 3} ${y - h + 23}l-6 7M${x + 25} ${y - h + 23}l6 7" stroke-width="1.3"/>`;
// The dog, her box's corner at x, y; and her pictures on the wall, by how grand they are.
const hound = (x, y, scale, width = 1.5) => (paper, ink) => `<g transform="translate(${x} ${y}) scale(${scale})">${dog.draw({ ink, width, coat: paper, skin: paper, bone: paper, tip: 'none', band: paper })}</g>`;
const picture = (x, y, w, h) => `<path d="M${x} ${y}h${w}v${h}h-${w}z"/><g transform="translate(${x + w / 2 - 22} ${y + h / 2 - 18}) scale(.22)">${dog.small('currentColor', 5)}</g>`;
// A small table with cards on it; its middle on the floor at x, y.
const cards = (x, y) => `<path d="M${x - 18} ${y - 30}h36v5h-36zM${x - 13} ${y - 25}V${y}M${x + 13} ${y - 25}V${y}"/><path d="M${x - 12} ${y - 30}l-3 -13l9 -2l3 13zM${x - 3} ${y - 30}v-14h9v14zM${x + 6} ${y - 30}l4 -13l8 3l-4 11" stroke-width="1.4"/>`;
// Everything but the ground is drawn a little smaller and to the left: the space at its right is the outside.
const layers = {
  // Behind the counter, which is drawn over it.
  keeper: `<path d="M341 262v-18q2 -14 22 -16q21 2 23 16v18z"/><path d="M352 214q0 -13 11 -13t11 13q0 13 -11 13t-11 -13zM354 218q2 14 9 16q8 -2 9 -16"/>`,
  counter: `<path d="M304 271V312H460V271z"/><path d="${front}" stroke-width="1.2"/><path d="M296 262h172v9H296z"/>${stools}`,
  'counter-scrap': `<path d="M306 270V312H458V270z"/><path d="M306 280l44 -4v36M368 274l40 6v32M408 282l50 -5M314 288l26 18M424 288v20M436 288v20M448 288v20" stroke-width="1.2"/><path d="M294 260l82 -3l94 4v9l-94 -4l-82 4z"/>${stools}`,
  'counter-polished': `<path d="M304 271V312H460V271z"/><path d="M314 278h36v27h-36zM362 278h36v27h-36zM410 278h40v27h-40z" stroke-width="1.3"/><path d="M294 257h176v6H294zM300 263h164v8H300zM300 307h164v5H300z"/><path d="M446 257v-16h9v16M450 241v-8h10v5"/>${stools}`,
  junk: `<g transform="translate(148 239) scale(1.35)">${junk}</g>`,
  lamps: lamp(190, 92, 34) + lamp(310, 110, 26),
  table: table(190, 312) + stool(136, 312) + stool(246, 312),
  'seating-benches': `<path d="M118 288h146v7H118zM126 295V312M256 295V312"/><path d="M128 268h126v7H128zM146 275V312M236 275V312"/>`,
  'seating-booths': `<path d="M112 238h13V290h26V312H112zM270 238h-13V290h-26V312H270z"/><path d="M112 250h13M270 250h-13M125 298h26M257 298h-26" stroke-width="1.2"/>${table(191, 312)}`,
  // In front of the door: the only wall left.
  cards: cards(67, 312),
  portrait: `<path d="M232 196h46v3l1 29h-47z" stroke-width="1.3"/><g transform="translate(234 196) scale(.21)">${dog.small('currentColor', 5)}</g>`,
  'portrait-plain': picture(228, 192, 54, 38),
  'portrait-framed': `<path d="M220 184h70v54h-70z"/><path d="M216 180h9v9h-9zM285 180h9v9h-9zM216 233h9v9h-9zM285 233h9v9h-9z" stroke-width="1.3"/>${picture(227, 191, 56, 40)}`,
  sign: `<g transform="translate(37 158)">${sign}</g>`,
  barrels: `<g transform="translate(279 312) scale(.62)">${keg(0, 0)}</g>`,
  // One at each end of the canopy, whose lamps clear its roof.
  'outside-lamps': post(489, 312, 175) + `<g transform="translate(1174 0) scale(-1 1)">${post(587, 312, 175)}</g>`,
  'outside-canopy': `<path d="M494 178L584 200V210L494 190z"/><path d="M500 192V312M578 209V312"/><path d="M508 193l5 9l5 -7l5 9l6 -7l5 9l5 -7l5 9l6 -6l5 9l5 -6l5 8" stroke-width="1.2" fill="none"/><g transform="translate(539 312) scale(.72)">${table(0, 0)}</g><g transform="translate(518 312) scale(.6)">${stool(0, 0)}</g><g transform="translate(562 312) scale(.6)">${stool(0, 0)}</g>`,
};
// The House over the shack's ground floor: the floors stand at 312 and 166, the roof at 60. The room is at the right, upstairs.
const window4 = (x, y, w, h) => `<path d="M${x} ${y}h${w}v${h}h-${w}zM${x + w / 2} ${y}v${h}M${x} ${y + h / 2}h${w}" stroke-width="1.4"/>`;
const house = `<path d="M22 60V312H480V60" fill="none"/><path d="M8 48H494V60H8z"/><path d="M8 48V34M494 48V34M8 40H494M66 48V40M124 48V40M182 48V40M240 48V40M298 48V40M356 48V40M414 48V40" stroke-width="1.3"/>
  <path d="M22 162H480V170H22z"/><path d="M30 78v50M30 190v40M472 78v50M472 190v60M36 166v4M96 166v4M156 166v4M216 166v4M276 166v4M336 166v4M396 166v4M456 166v4" stroke-width="1.2"/>
  <path d="M400 236h70M400 212h70"/>${[410, 424, 446, 460].map(x => bottle(x, 236, 18)).join('')}${[416, 440].map(x => bottle(x, 212, 18)).join('')}
  <path d="M40 312V206h54V312M84 260h5"/><path d="M46 222h42M46 240h42M46 280h42" stroke-width="1"/><path d="M99 312V162M111 312V162M99 298h12M99 280h12M99 262h12M99 244h12M99 226h12M99 208h12M99 190h12" stroke-width="1.4"/>`;
const bed = (x, y) => `<path d="M${x} ${y}V${y - 36}M${x + 64} ${y}V${y - 24}M${x} ${y - 9}h64v-9h-64z"/><path d="M${x + 3} ${y - 18}q2 -8 10 -8h6q5 1 5 8M${x + 24} ${y - 18}q18 -9 40 0"/>`;
const fan = (x, y, v) => `<path d="M${x} ${y}v${v}M${x - 5} ${y + v}h10v7h-10z"/><path d="M${x - 5} ${y + v + 2}l-26 -3v6l26 1zM${x + 5} ${y + v + 2}l26 -3v6l-26 1z"/>`;
const blade = (x, y, turn) => `<g transform="translate(${x} ${y}) rotate(${turn})"><path d="M-22 -2H10l6 2l-6 2H-22z"/><path d="M-22 -5v10M-22 0h-9" stroke-width="2.6"/></g>`;
// A mounted crossbow side on, aimed left; its foot at x, y.
const crossbow = (x, y) => `<path d="M${x - 9} ${y}h18M${x} ${y}v-13" stroke-width="2.4"/><path d="M${x - 15} ${y - 17}h34v5h-34z"/><path d="M${x - 11} ${y - 28}q-8 13 0 25" stroke-width="2.2" fill="none"/><path d="M${x - 11} ${y - 28}L${x + 8} ${y - 15}L${x - 11} ${y - 3}M${x + 19} ${y - 15}l5 7" stroke-width="1.2" fill="none"/>`;
const chair = (x, y) => `<path d="M${x} ${y - 11}h16v4h-16zM${x + 2} ${y - 7}v7M${x + 14} ${y - 7}v7M${x} ${y - 11}v-13h3v13"/>`;
// A small table with two arms locked over it; its middle on the floor at x, y.
const arms = (x, y) => `<path d="M${x - 20} ${y - 28}h40v5h-40zM${x - 15} ${y - 23}V${y}M${x + 15} ${y - 23}V${y}"/><path d="M${x - 16} ${y - 28}l11 -17l5 4l-7 13zM${x + 16} ${y - 28}l-11 -17l-5 4l7 13z"/><path d="M${x - 6} ${y - 46}q0 -7 6 -7t6 7q0 6 -6 6t-6 -6zM${x - 2} ${y - 52}l4 9" stroke-width="1.6"/>`;
const houseLayers = {
  lamps: lamp(190, 170, 8) + lamp(310, 170, 8),
  sign: `<path d="M22 184h-14M10 184v6" /><g transform="translate(-20 184) scale(.68)">${sign}</g>`,
};
const newLayers = {
  'roof-crossbow': crossbow(112, 40), 'roof-crossbow-2': `<g transform="translate(300 0) scale(-1 1)">${crossbow(0, 40)}</g>`, 'roof-chairs': chair(404, 40) + chair(436, 40),
  fans: fan(196, 60, 10) + fan(250, 170, 12),
  stove: '<path d="M34 134h34v26H34zM30 130h42v4H30zM38 160v6M64 160v6M42 141h18v12H42z"/><path d="M47 130V34h9v96"/><path d="M47 30q-5 -7 1 -12q6 -5 1 -12" stroke-width="1.3" fill="none"/>',
  boards: `<path d="M80 80h46v42H80z"/><path d="M80 80l-3 -4h52l-3 4" stroke-width="1.2"/>${blade(106, 92, 12)}${blade(106, 110, -12)}`,
  'top-shelf': `<path d="M400 189h70"/>${[408, 420, 433, 447, 461].map(x => bottle(x, 189, 16)).join('')}`,
  upstairs: table(190, 166) + stool(146, 166) + stool(234, 166),
  wrestling: `<g transform="translate(104 166) scale(.8)">${arms(0, 0)}</g>`,
  room: `<path d="M258 60h6V162h-6z"/>${bed(404, 162)}<path d="M376 144h22v18h-22zM376 150h22M385 149h4v4h-4z"/>`,
  'room-beds': bed(270, 162),
  'room-storage': [272, 303].map(x => `<path d="M${x} 72h26v48h-26zM${x + 13} 76v40M${x - 2} 72h30M${x + 3} 120v5M${x + 23} 120v5"/><path d="M${x + 3} 77h7v17h-7zM${x + 16} 77h7v17h-7zM${x + 3} 98h7v17h-7zM${x + 16} 98h7v17h-7zM${x + 11} 94v5M${x + 15} 94v5" stroke-width="1.2"/>`).join(''),
  'room-safe': '<path d="M344 132h26v30h-26zM348 136h18v22h-18z"/><path d="M357 143a4 4 0 1 0 .1 0M357 143v-3M361 147h3M353 147h-3" stroke-width="1.3"/>',
  'room-furnishings': `<path d="M414 84h44v30h-44z"/><path d="M419 109l10 -14l7 8l6 -5l11 11M445 91a3 3 0 1 0 .1 0" stroke-width="1.3"/><path d="M357 60v16M346 88l5 -12h12l5 12z"/><path d="M340 96l-5 6M374 96l5 6" stroke-width="1.3"/><path d="M338 162h38v5h-38z"/>`,
};
// The House from outside, 500 x 240, for the page that sells it.
const sale = `<path d="M-4 226H504"/><path d="M96 126H404V226H96z"/><path d="M78 40H422V118H78z"/><path d="M66 28H434V40H66zM66 28V14M434 28V14M66 20H434M112 28V20M158 28V20M204 28V20M250 28V20M296 28V20M342 28V20M388 28V20" /><path d="M72 118H428V126H72z"/>
  ${window4(108, 58, 44, 36)}${window4(178, 58, 44, 36)}${window4(278, 58, 44, 36)}${window4(348, 58, 44, 36)}${window4(300, 150, 66, 40)}<path d="M140 226V148h50V226M180 188h4"/><path d="M146 160h38M146 172h38M146 206h38" stroke-width="1.1"/>
  <path d="M96 134v84M102 142v60M398 142v70M90 48v62M410 48v62M236 40v78M264 40v78M236 126v100" stroke-width="1.1"/><path d="M206 134h16M222 134v5"/><g transform="translate(196 139) scale(.7)">${sign}</g>
  ${post(48, 226, 96)}<g transform="translate(446 226) scale(.8)">${keg(0, 0)}</g><g transform="translate(478 226) scale(.6)">${keg(0, 0)}</g>`;
// The two pictures of a choice's page, 230 x 160.
const choices = {
  'counter-scrap': `<path d="M8 74l106 -4l108 5v9L114 80L8 84zM20 84v66M210 84v66M20 150h190" /><path d="M20 96l62 -4v58M82 92l70 8v50M152 100l58 -6M30 104l40 34M168 108v34M182 108v34M196 108v34"/><path d="M92 112h8M92 138h8M134 116h8M134 138h8" stroke-width="3"/>${bottle(60, 72, 24)}${bottle(178, 73, 20)}`,
  'counter-polished': `<path d="M10 70h210v10H10zM18 80v66h194V80M10 146h210v7H10z"/><path d="M32 92h48v42H32zM91 92h48v42H91zM150 92h48v42h-48z"/><path d="M26 74h60M110 74h30" stroke-width="1"/>${[38, 54, 186].map(x => bottle(x, 70, 26)).join('')}<path d="M120 70v-22h14v22M127 48v-12h16v7"/>`,
  'seating-benches': `<path d="M30 74h170v10H30zM52 84V150M178 84V150M52 126H178"/><path d="M10 112h210v9H10zM22 121V150M208 121V150"/>${bottle(84, 74, 24)}${bottle(150, 74, 20)}<path d="M108 74v-12h12v12zM120 71h5v-6h-5"/>`,
  'seating-booths': `<path d="M12 34h20V112h34V150H12zM218 34h-20V112h-34V150H218z"/><path d="M12 48h20M218 48h-20M32 122h34M198 122h-34M18 60v44M212 60v44" stroke-width="1.3"/><path d="M70 90h90v9H70zM115 99V150M94 150h42"/>${bottle(96, 90, 24)}<path d="M128 90v-12h12v12zM140 87h5v-6h-5"/>`,
  'outside-lamps': `<g transform="translate(-440 -274) scale(1.2)">${post(420, 353, 104)}${post(500, 353, 104)}</g><path d="M10 150H220"/><path d="M92 150V96h34v54M118 124h3"/>`,
  'outside-canopy': `<path d="M14 40L216 62V74L14 54z"/><path d="M26 56V150M204 73V150M8 150H222"/><path d="M34 58l9 14l9 -12l9 14l9 -12l9 14l9 -12l9 14l9 -12l9 14l9 -12l9 14l9 -12l9 14l9 -12l9 14l9 -12l9 12" stroke-width="1.3" fill="none"/>${table(115, 150)}${stool(66, 150)}${stool(164, 150)}`,
};
Object.assign(choices, {
  'portrait-plain': `<path d="M22 12h186v132H22zM32 22h166v112H32z"/><path d="M22 12l10 10M208 12l-10 10M22 144l10 -10M208 144l-10 -10M36 112q40 -10 80 0t78 -2" stroke-width="1.3" fill="none"/>`,
  'portrait-framed': `<path d="M8 4h214v152H8zM32 26h166v108H32z"/><path d="M15 11h200v138H15zM26 20h178v120H26z" stroke-width="1.2" fill="none"/><path d="M2 -1h28v28H2zM200 -1h28v28h-28zM2 133h28v28H2zM200 133h28v28h-28z"/><path d="M16 5q9 8 0 16q-9 -8 0 -16M214 5q9 8 0 16q-9 -8 0 -16M16 139q9 8 0 16q-9 -8 0 -16M214 139q9 8 0 16q-9 -8 0 -16M100 4q15 14 30 0M100 156q15 -14 30 0" stroke-width="1.3"/><path d="M34 112q40 -10 80 0t82 -2" stroke-width="1.3" fill="none"/>`,
});
const icons = { cards: `<g transform="translate(26 52) scale(1.05)">${cards(0, 0)}</g>`, junk, lamps: lamp(30, 2, 6), table: `<g transform="translate(30 54) scale(.84)">${table(0, 0)}</g>`, sign, barrels: keg(30, 54) };
// Those of the House's pages are its drawing's own pieces, brought near.
const near = (id, x, y, scale) => `<g transform="scale(${scale}) translate(${-x} ${-y})">${newLayers[id]}</g>`;
const leatherIcons = {
  fans: `<g transform="translate(30 8)">${fan(0, 0, 18)}</g><path d="M8 44q8 5 15 0M37 44q8 5 15 0" stroke-width="1.3" fill="none"/>`,
  stove: '<path d="M14 26h32v24H14zM10 21h40v5H10zM18 50v6M42 50v6M21 33h18v11H21z"/><path d="M25 21V4h8v17"/>',
  boards: near('boards', 72, 72, 1), 'top-shelf': `<path d="M4 50h52M8 50v6M52 50v6"/>${bottle(14, 50, 34)}${bottle(30, 50, 42)}${bottle(46, 50, 30)}`,
  wrestling: `<g transform="translate(30 56) scale(.95)">${arms(0, 0)}</g>`,
  upstairs: `<path d="M4 56h12v-10h12v-10h12v-10h12" fill="none"/><path d="M4 40L40 9" stroke-width="1.3"/><g transform="translate(47 26) scale(.6)">${stool(0, 0)}</g>`,
  'roof-crossbow': `<g transform="translate(28 52) scale(1.45)">${crossbow(0, 0)}</g>`, 'roof-crossbow-2': `<g transform="translate(32 52) scale(-1.45 1.45)">${crossbow(0, 0)}</g>`,
  'roof-chairs': `<g transform="translate(4 52) scale(1.35)">${chair(0, 0)}${chair(22, 0)}</g>`,
  room: '<path d="M16 56V8h28V56M8 56h44M37 32h3"/><path d="M21 14h18v12H21zM21 34h18v14H21z" stroke-width="1.2"/>',
  'room-beds': `<g transform="translate(3 50) scale(.84)">${bed(0, 0)}</g>`, 'room-storage': near('room-storage', 268, 66, .92),
  'room-safe': '<path d="M12 10h36v42H12zM17 15h26v32H17zM16 52v4M44 52v4"/><path d="M30 24a7 7 0 1 0 .1 0M30 24v-4M37 31h4M23 31h-4" stroke-width="1.4"/>',
  'room-furnishings': '<path d="M8 10h44v36H8z"/><path d="M14 40l13 -18l9 10l7 -6l5 14M42 17a3 3 0 1 0 .1 0" stroke-width="1.4"/>',
};
// The lookout with one eye shut, and at the crossbow on the ground by the deck.
const squint = '<path d="M14 56q0 -18 16 -18t16 18z"/><path d="M18 26q0 -16 12 -16t12 16q0 13 -12 13t-12 -13z"/><path d="M8 18q22 -14 44 0q-22 -5 -44 0z"/><path d="M22 26h6M35 26a1.6 1.6 0 1 0 .1 0M27 33h7" stroke-width="1.8"/>';
const watch = `<path d="M-10 372V262M20 372V262M-10 368L20 318M20 368L-10 318M-10 316L20 266M20 316L-10 266M-10 317h30" fill="none"/><path d="M-16 256h43v6h-43z"/><g transform="translate(6 -47) scale(.82)"><path d="M8 370v-22q2 -14 13 -14t13 14v22z"/><path d="M13 325q0 -10 8 -10t8 10q0 10 -8 10t-8 -10zM6 319q15 -9 30 0z"/></g><g transform="translate(2 -49) scale(.82)">${crossbow(0, 372)}</g><path d="M27 256v-20" stroke-width="2.4"/>`;
// The swamp's bar in the same measure: the ground floor stands where the shack's does, so that everything bought fits, with a dome over it and
// a deck on legs under it. The Inn has the House's two floors.
const dome = (foot, high, rows) => { const w = 246, c = 251, at = (x, k) => foot - k * high * Math.sqrt(Math.max(0, 1 - ((x - c) / w) ** 2)); let d = '';
  for (let i = 0; i < rows.length; i++) { const k = rows[i], [a, b] = [i ? rows[i - 1] : 0, k]; const line = []; for (let x = c - w; x <= c + w; x += 12) line.push(`${x} ${at(x, k).toFixed(0)}`); d += `M${line.join('L')}`;
    for (let x = c - w + 22 + i % 2 * 19; x < c + w - 12; x += 38) d += `M${x} ${at(x, a).toFixed(0)}L${x + (c - x) * .03} ${at(x, b).toFixed(0)}`; }
  return `<path d="M${c - w} ${foot}A${w} ${high} 0 0 1 ${c + w} ${foot}z"/><path d="${d}" fill="none" stroke-width="1"/><path d="M${c - w - 4} ${foot}H${c + w + 4}v7H${c - w - 4}z"/>`; };
const chimneys = y => `<path d="M168 ${y + 9}v-14h-5v-8h22v8h-5v12zM320 ${y + 9}v-14h-5v-8h22v8h-5v12z"/><path d="M212 ${y}v-15M202 ${y - 15}h20l-4 6h-12zM250 ${y - 2}v-15M240 ${y - 17}h20l-4 6h-12zM286 ${y}v-15M276 ${y - 15}h20l-4 6h-12z" stroke-width="1.5"/>`;
const legs = `<path d="M-14 312H602V321H-14z"/><path d="${[4, 96, 188, 280, 372, 464, 556].map(x => `M${x} 321v52h9v-52`).join('')}" fill="none"/><path d="M13 326l83 42M105 368l83 -42M197 326l83 42M289 368l83 -42M381 326l83 42" stroke-width="1.3" fill="none"/>
  <path d="M560 286V312M592 286V312M558 292h40" stroke-width="1.6"/><path d="M602 321l34 46M594 321l34 46M604 332h-9M612 343h-9M620 354h-9M628 364h-9" stroke-width="1.5" fill="none"/>`;
const inside = shut => `<path d="M400 236h70M400 212h70"/>${[410, 424, 446, 460].map(x => bottle(x, 236, 18)).join('')}${[416, 440].map(x => bottle(x, 212, 18)).join('')}<path d="M40 312V206h54V312M84 260h5"/><path d="M67 206V312M46 222h16M46 280h16M72 222h16M72 280h16" stroke-width="1"/>`;
const swampBar = `<path d="M22 186V312H480V186" fill="none"/><path d="M30 206v40M472 200v90M116 196v22M206 196v14M296 196v18M392 196v10" stroke-width="1.2"/>${dome(186, 150, [.4, .7, 1])}${chimneys(36)}${inside()}${legs}`;
const swampInn = `<path d="M22 100V312H480V100" fill="none"/>${dome(100, 128, [.45, .8])}${chimneys(-28)}<path d="M14 162H488V170H14z"/><path d="M30 112v30M30 190v40M472 112v30M472 190v60M36 166v4M96 166v4M156 166v4M216 166v4M276 166v4M336 166v4M396 166v4M456 166v4" stroke-width="1.2"/>
  ${inside()}<path d="M99 312V162M111 312V162M99 298h12M99 280h12M99 262h12M99 244h12M99 226h12M99 208h12M99 190h12" stroke-width="1.4"/>${legs}`;
const water = '<path d="M-6 314Q14 309 34 314T74 314T114 314T154 314T194 314T234 314T274 314T314 314T354 314T394 314T434 314T474 314T508 312M20 323Q40 319 60 323T100 323M210 322Q230 318 250 322T290 322M400 323Q420 319 440 323T480 323" stroke-width="1.6" fill="none"/>';
// What each bar's drawings are made of. The swamp's stands on its deck, so it is a little smaller and higher.
// The bunkhouse next door, in the same measure: a door at the left, then the stove, a bench with somebody's boots by it, and the beds in a row.
// More of them go over the first, on posts.
const over = x => bed(x, 258) + `<path d="M${x} 258V276M${x + 64} 258V288"/>`;
const bunkRoom = `<path d="M32 312V214h38V312M62 264h4"/><path d="M36 228h30M36 244h30M36 284h30" stroke-width="1"/>`;
const bunks = (walls, hang, more) => ({
  bunk: walls + bunkRoom + [148, 228, 308, 388].map(x => bed(x, 312)).join('') + lamp(220, hang, 4), 'bunk-beds': more.map(over).join(''),
  'bunk-stove': '<path d="M76 288h22v18H76zM73 285h28v3H73zM79 306v6M95 306v6M81 293h12v8H81z"/><path d="M84 285V176h7v109"/>',
  'bunk-seats': '<path d="M106 298h34v4h-34zM110 302v10M136 302v10"/><path d="M114 312v-7h4v4h5v3zM125 312v-7h4v4h5v3z" stroke-width="1.5"/>',
  'bunk-furnishings': `<path d="M392 ${hang + 32}h76"/>${bottle(404, hang + 32, 20)}<path d="M418 ${hang + 32}v-14h6v14M426 ${hang + 32}v-17h6v17M434 ${hang + 32}l5 -15l6 2l-5 13M398 ${hang + 32}v5M462 ${hang + 32}v5"/><path d="M146 314h146v5H146zM168 314v5M218 314v5M270 314v5" stroke-width="1.5"/>`,
});
const shackWalls = shack().replace(/<path d="M400 224[\s\S]*$/, '');
const longHouse = `<path d="M22 196V312H480V196" fill="none"/><path d="M-4 196L42 118H460L506 196z"/><path d="M8 176H494M20 157H482M31 138H471" stroke-width="1.2"/><path d="${[60, 110, 160, 210, 260, 310, 360, 410].map((x, i) => `M${x} 118v20M${x + 18} 138v19M${x - 6} 157v19M${x + 14} 176v20`).join('')}" stroke-width="1"/><path d="M-4 196H506v7H-4z"/><path d="M30 214v34M472 214v70" stroke-width="1.2"/>${legs}`;
const bunkIcons = {
  bunk: '<path d="M4 30L14 12H46L56 30zM10 30V52H50V30"/><path d="M10 21H50" stroke-width="1.2"/><g transform="translate(16 51) scale(.44)">' + bed(0, 0) + '</g>',
  'bunk-beds': `<g transform="translate(3 30) scale(.6)">${bed(0, 0)}</g><g transform="translate(17 54) scale(.6)">${bed(0, 0)}</g>`, 'bunk-stove': leatherIcons.stove,
  'bunk-seats': '<path d="M4 26h52v6H4zM10 32v22M50 32v22"/><path d="M18 54V42h6v7h8v5zM34 54V42h6v7h8v5z" stroke-width="1.6"/>',
  'bunk-furnishings': `<path d="M8 28h44M14 28v6M46 28v6"/>${bottle(18, 28, 20)}<path d="M28 28V14h6v14M35 28V11h6v17"/><path d="M6 44h48v9H6zM14 44v9M30 44v9M46 44v9" stroke-width="1.6"/>`,
};

const looks = {
  hub: { bunk: bunks(shackWalls, 180, [148, 228]),  first: shack(), second: house, sale: () => sale, ground: '<path d="M-6 312H508"/>', small: body => `<g transform="translate(8 50) scale(.84)">${body}</g>`, layers, emblem: (paper, ink) => hound(0, 0, 1)(paper, ink), sitter: (paper, ink) => hound(52, 27, .62, 2)(paper, ink) },
  rat: { bunk: bunks(longHouse, 200, [148, 228, 308, 388]), first: swampBar, second: swampInn, sale: () => `<g transform="translate(52 28) scale(.6)">${swampInn}</g>`, ground: water, small: body => `<g transform="translate(17 35) scale(.76)">${body}</g>`,
    layers: { ...layers, lamps: lamp(190, 42, 78) + lamp(310, 42, 88), ...Object.fromEntries(['portrait', 'portrait-plain', 'portrait-framed'].map(id => [id, layers[id].replace(dog.small('currentColor', 5), rat.draw({ ink: 'currentColor', width: 5 }))])),
      'outside-lamps': post(500, 312, 130) + `<g transform="translate(1152 0) scale(-1 1)">${post(587, 312, 130)}</g>`, watch, 'watch-lookout': watch }, emblem: (paper, ink) => rat.draw({ ink, coat: paper, width: 2.6 }),
    upstairs: {
      'roof-crossbow': `<g transform="translate(582 312) scale(.8)">${crossbow(0, 0)}</g>`, 'roof-crossbow-2': `<g transform="translate(-2 312) scale(-.8 .8)">${crossbow(0, 0)}</g>`,
      'roof-chairs': `<g transform="translate(24 312) scale(.72)">${chair(0, 0)}${chair(-26, 0)}</g>`,
    },
    icons: { watch: leatherIcons['roof-crossbow'], 'watch-lookout': squint },
    sitter: (paper, ink) => `<g transform="translate(54 28) scale(.6)">${rat.draw({ ink, coat: paper, width: 3 })}</g>` },
};
const draw = (paper, body, box, w, h, colour, dash) => `<svg color="${colour}" width="${w}" height="${h}" viewBox="${box}" style="display:block" fill="${dash ? 'none' : paper + '99'}" stroke="${colour}"
  stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" ${dash ? 'stroke-dasharray="7 6"' : ''}><defs>${wobble}</defs><g filter="url(#wobble)">${body}</g></svg>`;

(async () => {
  const browser = await chromium.launch();
  // The second and third words: only the books, and the pictures, whose names begin with or hold them.
  const shot = async (name, html, w, h, scale, options = {}) => {
    if (process.argv[4] && !name.includes(process.argv[4])) return;
    const p = await browser.newPage({ viewport: { width: w, height: h }, deviceScaleFactor: scale });
    await p.setContent(`<style>${css}*{margin:0}body{background:none}</style>${html}`);
    await p.screenshot({ path: `${out}/${name}`, omitBackground: true, ...options });
    await p.close();
  };
  const only = process.argv[3] || '';
  for (const [name, { paper, html }] of Object.entries(books)) {
    if (!name.startsWith(only)) continue;
    const { first, second, sale, ground, small, layers, emblem, sitter, upstairs, bunk, icons: own } = looks[name.split('/')[1] ? name.split('/')[0] : 'hub'];
    fs.mkdirSync(`${out}/${name}`, { recursive: true });
    await shot(`${name}/book.jpg`, html, 1200, 762, 1.7, { type: 'jpeg', quality: 88, omitBackground: false });
    const scene = (body, colour, dash) => draw(paper, body, '-6 0 514 330', 514, 330, colour, dash);
    await shot(`${name}/bar-shack.png`, scene(small(first) + ground, ink), 514, 330, 2);
    for (const [id, body] of Object.entries(layers)) {
      await shot(`${name}/bar-${id}.png`, scene(small(body), ink), 514, 330, 2);
      if (id !== 'counter' && id !== 'portrait') await shot(`${name}/bar-${id}-next.png`, scene(small(body), red, true), 514, 330, 2);
    }
    // The leather book is the House's: it alone shows what is bought for it. The other two only show it for sale.
    const both = async (id, body) => {
      await shot(`${name}/${id}.png`, scene(small(body), ink), 514, 330, 2);
      await shot(`${name}/${id}-next.png`, scene(small(body), red, true), 514, 330, 2);
    };
    const leather = name.endsWith('leather');
    if (leather) await shot(`${name}/house.png`, scene(small(second) + ground, ink), 514, 330, 2);
    else await shot(`${name}/house-next.png`, scene(small(second), red, true), 514, 330, 2), await shot(`${name}/sale-house.png`, draw(paper, sale(), '0 -20 500 252', 500, 240, ink), 500, 240, 2);
    for (const [id, body] of Object.entries(houseLayers)) await both(`house-${id}`, body);
    if (leather) {
      for (const [id, body] of Object.entries({ ...newLayers, ...upstairs })) await both(`bar-${id}`, body);
      for (const [id, body] of Object.entries(bunk)) {
        const under = id === 'bunk' ? ground : '';
        await shot(`${name}/bar-${id}.png`, scene(small(body) + under, ink), 514, 330, 2);
        await shot(`${name}/bar-${id}-next.png`, scene(small(body), red, true), 514, 330, 2);
      }
      for (const [id, body] of Object.entries({ ...leatherIcons, ...bunkIcons })) await shot(`${name}/icon-${id}.png`, draw(paper, body, '0 0 60 60', 60, 60, ink), 60, 60, 3);
    }
    await shot(`${name}/bonedog.png`, draw(paper, emblem(paper, ink), '0 0 200 150', 208, 156, ink), 208, 156, 1);
    for (const [id, body] of Object.entries({ ...icons, ...own })) await shot(`${name}/icon-${id}.png`, draw(paper, body, '0 0 60 60', 60, 60, ink), 60, 60, 3);
    for (const [id, body] of Object.entries(choices)) await shot(`${name}/choice-${id}.png`, draw(paper, id.startsWith('portrait') ? body + sitter(paper, ink) : body, '0 0 230 160', 230, 160, ink), 230, 160, 2);
  }

  if (only) { await browser.close(); return; }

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
