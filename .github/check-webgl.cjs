// Run against the exact files that will be deployed, including Unity's loader.
const { chromium } = require('playwright-core');
const { PNG } = require('pngjs');

async function check() {
  const browser = await chromium.launch({
    channel: 'chrome',
    args: ['--enable-unsafe-swiftshader', '--use-angle=swiftshader']
  });
  try {
    const page = await browser.newPage({hasTouch: true, viewport: {width: 1000, height: 625}});
    const results = new Set();
    const presets = [];
    let failure;
    page.on('pageerror', error => { failure = error.message; });
    page.on('console', message => {
      const preset = message.text().match(/Reaction preset ([012])/);
      if (preset) presets.push(preset[1]);
      const result = message.text().match(/Training (FreeKick|Machine) 1\/18/);
      if (result) results.add(result[1]);
      if (/Exception:|RuntimeError:|Aborted\(/.test(message.text())) {
        failure = message.text().split('\n')[0];
      }
    });
    await page.goto(process.argv[2]);
    const canvas = page.locator('#unity-canvas');
    for (let attempt = 0; attempt < 18; attempt++) {
      await page.waitForTimeout(3000);
      if (failure) throw new Error(failure);
      const { data, width, height } = PNG.sync.read(await canvas.screenshot());
      // Ignore the HUD and require green turf in the middle of the frame.
      let turf = 0;
      for (let y = Math.floor(height / 3); y < height; y++) {
        for (let x = Math.floor(width / 3); x < width * 2 / 3; x++) {
          const i = 4 * (y * width + x);
          const green = data[i + 1];
          if (green > 35 && green > data[i] * 1.25 && green > data[i + 2] * 1.1) turf++;
        }
      }
      if (turf > width * height * .015) {
        console.log('::notice::WebGL rendered the pitch in Chrome (' + turf + ' turf pixels)');
        if (!await page.evaluate(() => typeof window.mkInput === 'function')) throw new Error('Missing WebGL controls');
        const client = await page.context().newCDPSession(page);
        const box = await canvas.boundingBox();
        const scale = Math.min(box.width / 1000, box.height / 600);
        async function tap(x,y) {
          const touchPoints = [{x:box.x+x*scale, y:box.y+y*scale, id:1}];
          await client.send('Input.dispatchTouchEvent',{type:'touchStart', touchPoints});
          await page.waitForTimeout(420);
          await client.send('Input.dispatchTouchEvent',{type:'touchEnd', touchPoints:[]});
          await page.waitForTimeout(420);
        }
        const left=box.width/scale/2-372, top=box.height/scale/2-264;
        for (const [mode, offset] of [['FreeKick',376], ['Machine',564]]) {
          await tap(80,40);
          if (mode==='FreeKick') {
            for (let i=0;i<3;i++) await tap(left+570,top+23);
            if (presets.join('')!=='120') throw new Error('Touch reaction presets failed: '+presets.join(''));
            console.log('::notice::All three reaction presets selected by touch');
          }
          await tap(left+offset+90,top+109);
          await tap(left+494,top+478);
          for (let i=0; i<36 && !results.has(mode) && !failure; i++) await page.waitForTimeout(1000);
          if (failure) throw new Error(failure);
          if (!results.has(mode)) throw new Error('No shot recorded after touch selection of '+mode);
          console.log('::notice::Touch selection and first shot confirmed in '+mode);
        }
        return;
      }
    }
    throw new Error('Unity did not render the pitch within the startup window');
  } finally {
    await browser.close();
  }
}
check().catch(error => {
  console.log('::error::' + error.message.split('\n')[0]);
  process.exitCode = 1;
});
