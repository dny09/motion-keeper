// Run against the exact files that will be deployed, including Unity's loader.
const { chromium } = require('playwright-core');
const { PNG } = require('pngjs');

async function check() {
  const browser = await chromium.launch({
    channel: 'chrome',
    args: ['--enable-unsafe-swiftshader', '--use-angle=swiftshader']
  });
  try {
    const page = await browser.newPage();
    let failure;
    page.on('pageerror', error => { failure = error.message; });
    page.on('console', message => {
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
        await canvas.click();
        for (const key of ['F3', 'F4']) {
          await page.keyboard.press(key, {delay: 350});
          await page.waitForTimeout(5500);
          if (failure) throw new Error(failure);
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
