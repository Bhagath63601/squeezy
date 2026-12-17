# Motion graphics

Promo videos for Squeezy. This folder isn't part of the app or its build.

## promo

`promo/squeezy-promo-landscape.mp4` is the 30-second, 1920×1080 promo video. The README shows `promo/squeezy-promo-preview.webp`, a silent preview at 1.5× speed, and links it to the video.

## launch

A 26-second, 1920×1080 launch video that shows both donuts: the compressor (Ctrl + drag) and the converter (Ctrl + Shift + drag).

- `launch/index.html` draws every frame from the time alone, through `render(t)`. Open it in a browser and call `render(5)` in the console to see a single moment.
- `launch/render.js` captures each frame with Playwright and encodes them with ffmpeg.
- `launch/audio.py` makes the soundtrack: the music and the clicks timed to the video. It needs numpy.
- `launch/out/squeezy-launch.mp4` is the finished video.

To render it again (Node with Playwright, Python with numpy, and ffmpeg):

```sh
cd motion/launch
python3 audio.py
node render.js out/frames.mp4
ffmpeg -i out/frames.mp4 -i out/audio.wav -c:v copy -c:a aac -b:a 192k -shortest out/squeezy-launch.mp4
```

`node render.js --shots 5 9.4 18` saves single frames as `out/shot-<time>.png`, which is quicker for checking a change.
