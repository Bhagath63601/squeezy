// Renders the video frames with Playwright and encodes them with ffmpeg.
//   node render.js out/frames.mp4            every frame
//   node render.js --shots 3.5 6.2 9         single frames, saved to out/shot-<t>.png
const { chromium } = require('playwright');
const { spawn } = require('child_process');
const path = require('path');
const FPS = 30, DUR = 26, W = 1920, H = 1080;

(async () => {
  const args = process.argv.slice(2);
  const browser = await chromium.launch();
  const page = await browser.newPage({ viewport: { width: W, height: H } });
  await page.goto('file://' + path.join(__dirname, 'index.html'));
  await page.waitForTimeout(800);
  if (args[0] === '--shots') {
    for (const t of args.slice(1).map(Number)) {
      await page.evaluate(([t]) => render(t, Math.round(t * 30)), [t]);
      await page.screenshot({ path: path.join(__dirname, 'out', `shot-${t.toFixed(2)}.png`) });
    }
  } else {
    const ff = spawn('ffmpeg', ['-y', '-loglevel', 'error', '-f', 'image2pipe', '-framerate', String(FPS), '-c:v', 'png', '-i', '-',
      '-c:v', 'libx264', '-preset', 'slow', '-crf', '17', '-pix_fmt', 'yuv420p', '-movflags', '+faststart', args[0]], { stdio: ['pipe', 'inherit', 'inherit'] });
    for (let f = 0; f < FPS * DUR; f++) {
      await page.evaluate(([t, f]) => render(t, f), [f / FPS, f]);
      const buf = await page.screenshot({ type: 'png' });
      if (!ff.stdin.write(buf)) await new Promise(r => ff.stdin.once('drain', r));
    }
    ff.stdin.end();
    await new Promise(r => ff.on('close', r));
  }
  await browser.close();
})();
