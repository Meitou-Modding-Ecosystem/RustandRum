// The Drowned Rat's rat: soaked, sat with its tail round a tankard. 200 x 150, in the hand of the ledger's other drawings.
const body = 'M62 122Q44 104 52 78Q60 54 84 46Q88 32 104 27Q124 22 140 36L163 52Q168 57 162 61Q146 68 130 66Q128 78 132 92Q138 112 130 122z';
const ears = ['M96 36Q84 30 84 18Q86 8 97 12Q108 17 108 29', 'M116 28Q112 16 121 11Q131 9 132 20Q132 27 127 30'];
// All of it that is filled.
exports.shape = `${body}${ears.join('z')}zM150 92h22v30h-22z`;
exports.draw = ({ ink, width = 2, coat = 'none', cup = coat }) => `<g fill="none" stroke="${ink}" stroke-width="${width}" stroke-linecap="round" stroke-linejoin="round">
  <path d="${body}" fill="${coat}"/>
  <path d="${ears[0]}" fill="${coat}"/><path d="M92 24q1 -6 6 -5" />
  <path d="${ears[1]}" fill="${coat}"/>
  <path d="M134 41q4 -3 7 0M137 41v3" stroke-width="${width * 1.5}"/><path d="M163 52l5 3l-5 5" />
  <path d="M150 58l22 -4M150 60l24 3M149 62l20 10" stroke-width="${width * .6}"/>
  <path d="M146 65l3 6l3 -7"/>
  <path d="M112 84Q126 86 142 80M114 92Q130 95 145 88M142 80l7 1l-5 3l6 2l-6 2"/>
  <path d="M84 122Q74 104 90 94Q106 90 110 108Q110 118 104 122"/><path d="M96 122h26q8 -5 -2 -8h-12"/>
  <path d="M58 118Q30 120 22 106Q16 92 30 90Q42 92 38 102Q30 104 28 98"/>
  <path d="M66 74l-5 8M74 64l-5 9M70 88l-6 8M82 58l-4 8M78 80l-5 9M94 50l-3 8" stroke-width="${width * .7}"/>
  <path d="M172 98q12 0 12 9t-12 9"/><path d="M150 92h22v30h-22zM150 98q4 4 8 0t7 0t7 -1" fill="${cup}"/>
  <path d="M56 50q-4 6 0 8q4 -2 0 -8zM46 66q-4 6 0 8q4 -2 0 -8zM170 74q-4 6 0 8q4 -2 0 -8zM74 34q-3 5 0 7q4 -2 0 -7z" stroke-width="${width * .7}"/>
  <path d="M10 128Q24 122 38 128T66 128T94 128T122 128T150 128T178 128T194 127M30 138Q44 133 58 138T86 138T114 138T142 138T166 138" stroke-width="${width * .8}"/></g>`;
