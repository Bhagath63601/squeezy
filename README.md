# Squeezy

A drag-and-drop file compressor for Windows. Drop images, PDFs, videos or Office files on it, pick a size target like "Under 2 MB", and it finds the best quality that fits.

Squeezy is planned as a fork of [Filee](https://github.com/KnifeLemon/Filee) (MIT), reusing its drag gesture, donut menu, on-demand engine downloader and preset toolbars, with compression in place of conversion.

## What it does

- **Three modes:** Lossless ("smallest, same quality"), Quality (High, Balanced, Small) and Target size (50 KB, 100 KB, 500 KB, 1 MB, 2 MB, 10 MB, 25 MB or custom).
- **Never worse:** if the result isn't smaller, the original is kept.
- **Safe output:** writes `name-small.ext` next to the original; overwrite is opt-in.

## Engines

| File type | Lossless | Lossy | Phase |
| --- | --- | --- | --- |
| JPEG | jpegtran | mozjpeg | MVP |
| PNG | oxipng | pngquant (downloaded on demand) | MVP |
| WebP | cwebp lossless | cwebp | MVP |
| PDF | qpdf | Ghostscript (downloaded on demand) | MVP |
| Video, audio | - | FFmpeg (downloaded on demand) | Phase 2 |
| DOCX, XLSX, PPTX | re-zip | shrink embedded images, re-zip | Phase 2 |

Copyleft engines (Ghostscript AGPL, pngquant GPL, FFmpeg builds with x264 GPL) are downloaded when first needed and run as separate programs, never bundled.

## Roadmap

1. **MVP:** JPEG, PNG, WebP, PDF; drop window; Explorer right-click menu; results panel with before and after sizes.
2. **Phase 2:** Filee's gesture menu; video and audio; Office files; before and after preview.
3. **Phase 3:** AVIF; folders to ZIP or 7z; watch folders; CLI; GPU video encoding.

## Build order

1. Bring in Filee's source, keeping its MIT license and copyright notice, and build it with the .NET 10 SDK.
2. Rename, and hide the converters behind a flag.
3. Add an `ICompressor` interface: `CanHandle`, `CompressLossless`, `CompressQuality`, `CompressToSize`.
4. JPEG and PNG compressors with a binary search for target size, plus tests.
5. PDF via qpdf and Ghostscript presets.
6. Drop window, results panel, right-click menu.
7. Installer (Inno Setup) and portable ZIP on GitHub Releases.

Full plan: see the build plan doc.
