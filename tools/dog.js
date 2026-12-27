// The bonedog the bar is named after, side on and looking left, in a 200 x 150 box: a plated skull, ears that hang to the chest, a mane, a braid of
// bone down her side and a coat to her knees. She has lost a front leg, and what is left of it is bandaged.
let seed = 5;
const rnd = (a, b) => { seed = (seed * 1103515245 + 12345) % 2147483648; return a + (b - a) * seed / 2147483648; };
const at = (line, t) => {
  const k = Math.min(line.length - 2, Math.floor(t * (line.length - 1))), f = t * (line.length - 1) - k;
  return [0, 1].map(i => line[k][i] + (line[k + 1][i] - line[k][i]) * f);
};
// Tufts along a line, each leaning by dx, dy; `long` gives their length along the way.
const tufts = (line, n, dx, dy, long = () => 1) => [...Array(n).keys()].map(i => {
  const [x, y] = at(line, (i + .35) / n), [u, v] = at(line, (i + 1) / n), l = long((i + .5) / n) * rnd(.65, 1.25);
  return `L${(x + dx * l).toFixed(1)} ${(y + dy * l).toFixed(1)}L${u.toFixed(1)} ${v.toFixed(1)}`;
}).join('');
const back = [[62, 42], [74, 33], [90, 28], [108, 31], [130, 38], [152, 44], [172, 50], [183, 60]];
const rump = [[183, 60], [188, 72], [186, 84], [181, 95]], hem = [[181, 95], [168, 92], [153, 86], [138, 83], [122, 84], [106, 89], [92, 93], [78, 92], [67, 86]], chest = [[67, 86], [62, 78], [61, 68], [62, 56]];
const coat = `M62 42${tufts(back, 34, 13, -8, t => .45 + .95 * Math.sin(Math.PI * Math.min(1, .12 + t * 1.15)))}${tufts(rump, 9, 4, 7)}${tufts(hem, 34, 4, 9)}${tufts(chest, 9, 0, 7)}z`;
const foot = (x, y) => `L${x - 11} ${y + 3}Q${x - 15} ${y + 5} ${x - 15} ${y + 9}L${x + 1} ${y + 9}`;
const legs = [
  // The front one she still has, a hind one further off, and the near hind one.
  `M82 84L83 112L80 129${foot(80, 131)}L88 133L91 114L95 84z`, `M146 80L153 103L147 119L144 131${foot(144, 131)}L152 132L157 116L163 100L164 80z`,
  `M160 82L176 106L170 121L167 132${foot(167, 132)}L176 134L180 121L187 104L183 80z`,
];
const claws = [80, 144, 167].map((x, i) => { const y = i === 2 ? 141 : 140; return `M${x - 14} ${y - 1}l-3 1M${x - 10} ${y - 5}v4M${x - 6} ${y - 6}v5`; }).join('');
const skull = 'M66 34L57 31Q48 30 42 35L37 41L24 52L13 60Q9 63 11 67Q13 70 18 70L24 71L38 69Q46 70 52 67L62 63Q70 52 66 34z';
const plates = 'M42 35L46 43L37 41M46 43L55 40L57 31M55 40L62 45L67 40M46 43L44 52L33 49M44 52L54 53L62 45M54 53L58 63M33 49L24 52M33 49L30 58L20 57';
const spines = 'M44 34L43 27L50 31L50 24L57 30L59 23L64 32L69 27L68 38Q58 28 44 34z';
const mouth = 'M14 68Q28 62 42 63L50 61M20 66l1 5l2 -5M28 64l1 5l2 -5M36 63l1 4l2 -4', nose = 'M13 59Q8 61 9 66Q11 68 15 66L18 59z', eye = [40, 51];
const ear = 'M56 48Q50 58 51 72Q51 84 56 91Q61 93 65 86Q70 72 66 56Q62 46 56 48z', earTip = 'M51 78L54 82L57 78L60 83L63 78L67 80Q66 88 62 95L59 90L56 96L54 89Q51 85 51 78z';
// The braid: a row of small bones, laid like a rope.
const course = [[68, 45], [84, 48], [102, 51], [122, 52], [142, 54], [160, 58], [174, 65], [180, 73]];
const braid = [...Array(23).keys()].map(i => { const [x, y] = at(course, i / 22); return `M${(x - 2.8).toFixed(1)} ${(y + 3).toFixed(1)}L${(x + .6).toFixed(1)} ${(y - 3.6).toFixed(1)}q3.4 .2 3.6 2.4L${(x + 1).toFixed(1)} ${(y + 4).toFixed(1)}q-2.6 .8 -3.8 -1z`; }).join('');
const fur = [...Array(46).keys()].map(i => { const t = (i % 23 + rnd(.1, .9)) / 23, [x, y] = at(course, t), low = i < 23, k = rnd(.7, 1.3), d = low ? rnd(8, 14) : rnd(22, 28), up = i % 3 === 0 && t < .8; return up ? `M${(x + 2).toFixed(1)} ${(y - 7).toFixed(1)}l${(11 * k).toFixed(1)} ${(-7 * k).toFixed(1)}` : `M${x.toFixed(1)} ${(y + d).toFixed(1)}q1 ${(5 * k).toFixed(1)} ${(4 * k).toFixed(1)} ${(10 * k).toFixed(1)}`; }).join('');
const stump = 'M59 80L58 101Q58 108 64 109Q71 109 72 102L76 82z', wraps = 'M59 94L73 91M58 99L72 96M59 105L71 101';

/** Her whole picture: colours by part ('none' for an outline alone), the ink and its width. */
const draw = ({ ink, width: w, coat: hair = 'none', skin = 'none', bone = 'none', tip = hair, band = 'none', stain = 'none', eyes = ink, dark = ink }) => {
  const p = (d, fill, k = 1) => `<path d="${d}" fill="${fill}" stroke="${ink}" stroke-width="${(w * k).toFixed(2)}"/>`;
  return `<g stroke-linejoin="round" stroke-linecap="round">${legs.map(d => p(d, skin)).join('')}${p(claws, 'none', .6)}`
    + `${p(stump, band)}${p(wraps, 'none', .55)}${stain === 'none' ? '' : `<path d="M61 107q4 3 8 -1l-1 -5l-6 1z" fill="${stain}"/>`}${p(coat, hair)}${p(fur, 'none', .5)}${p(braid, bone, .55)}${p(spines, bone, .7)}${p(skull, bone)}${p(plates, 'none', .5)}${p(mouth, 'none', .6)}`
    + `<path d="${nose}" fill="${dark}"/><circle cx="${eye[0]}" cy="${eye[1] + 1}" r="1.7" fill="${eyes}" stroke="${ink}" stroke-width="${(w * .4).toFixed(2)}"/>${p(ear, skin)}${tip === 'none' ? p('M51 78L54 82L57 78L60 83L63 78L67 80', 'none', .6) : p(earTip, tip, .6)}</g>`;
};
/** Only the big shapes, for where she is very small. */
const small = (ink, width, fill = 'none') => `<g stroke="${ink}" stroke-width="${width}" stroke-linejoin="round" fill="${fill}">${[...legs, stump, coat, skull, ear].map(d => `<path d="${d}"/>`).join('')}</g>`;
module.exports = { draw, small, coat };
