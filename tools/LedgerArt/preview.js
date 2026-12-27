// Draws the ledger as the game's interface lays it out, without the game: run the tests with LEDGER_PREVIEW=<folder>, then
// node tools/LedgerArt/preview.js <folder>. Close to the game's own drawing, not the same.
const { chromium } = require('playwright'), fs = require('fs'), path = require('path');
const folder = path.resolve(process.argv[2]), art = path.resolve(__dirname, '../../ThreeLeggedBonedog/items/ledger');
const data = f => `data:image/${f.endsWith('jpg') ? 'jpeg' : 'png'};base64,` + fs.readFileSync(path.join(art, f)).toString('base64');
(async () => {
  const browser = await chromium.launch(), p = await browser.newPage({ viewport: { width: 1920, height: 1080 } });
  for (const name of fs.readdirSync(folder).filter(f => f.endsWith('.json'))) {
    const nodes = JSON.parse(fs.readFileSync(path.join(folder, name)));
    const file = n => (n.Properties.ImageTexture || '').replace(/\\/g, '/').split('/items/ledger/')[1] || '';
    const pictures = Object.fromEntries([...new Set(nodes.map(file).filter(Boolean))].map(f => [f, data(f)]));
    await p.setContent('<body style="margin:0;background:#6f6353"><canvas width="1920" height="1080"></canvas>');
    await p.evaluate(async ([nodes, files, pictures]) => {
      const images = {};
      for (const [f, url] of Object.entries(pictures)) { images[f] = new Image(); images[f].src = url; await images[f].decode(); }
      const c = document.querySelector('canvas').getContext('2d'), t = document.createElement('canvas'), tc = t.getContext('2d');
      const css = v => `rgba(${v.slice(0, 3).map(x => Math.round(x * 255))},${v[3]})`;
      c.imageSmoothingQuality = 'high';
      nodes.forEach((n, i) => {
        if (!files[i]) { c.globalAlpha = n.Enabled ? 1 : .35; c.fillStyle = css(n.Fill); c.fillRect(n.X, n.Y, n.W, n.H); return; }
        const image = images[files[i]], r = n.Properties.ImageRect?.split(' ').map(Number) || [0, 0, image.width, image.height];
        c.globalAlpha = Number(n.Properties.Alpha || 1);
        if (!n.Properties.Colour) { c.drawImage(image, ...r, n.X, n.Y, n.W, n.H); return; }
        t.width = r[2]; t.height = r[3];
        tc.drawImage(image, ...r, 0, 0, r[2], r[3]);
        tc.globalCompositeOperation = 'source-in'; tc.fillStyle = css(n.Properties.Colour.split(' ').map(Number)); tc.fillRect(0, 0, r[2], r[3]);
        c.drawImage(t, n.X, n.Y, n.W, n.H);
      });
    }, [nodes, nodes.map(file), pictures]);
    await p.screenshot({ path: path.join(folder, name.replace('.json', '.png')) });
  }
  await browser.close();
})();
