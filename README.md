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

## Current state

This repository holds Filee's source (MIT; its notice is kept in [LICENSE-Filee](LICENSE-Filee)) with Squeezy's first features added. The app shows itself as Squeezy and keeps its own settings, so it runs next to an installed Filee; the code projects are still named `Filee.*`.

**Two donuts** (hold the keys, then drag files from Explorer):

| Gesture | Donut | Slices |
| --- | --- | --- |
| Ctrl + drag (Option on macOS) | Compressor | Compress to size, Lossless, Compress image / PDF / video / audio, Half size, Remove metadata, Zip |
| Ctrl + Shift + drag | Converter | Filee's converters and tools for those files (PNG, JPG, DOCX, XLSX, ...) |

Both gestures can be changed in Settings → Triggers. `BuiltInData.FileeLayout` switches back to Filee's one-donut layout; Filee's own tests run with it on.

**Compress to size:**

- Ctrl + drag images (JPEG, PNG, WebP and more) or PDFs and choose **Compress to size**. It asks for a target (50 KB, 100 KB, 500 KB, 1 MB, 2 MB, 10 MB, 25 MB or a typed size) and writes `name-small.ext` under it.
- Images: binary search on quality (at most about 7 tries), then a smaller picture if quality 30 still doesn't fit.
- PDF: a ladder of resolution and quality steps through the built-in compressor and Ghostscript (if installed), keeping the smaller one at each step.
- If the result isn't smaller, the original is kept.
- Measured on test files: a 4.3 MB photo became 49 KB; a 24.6 MB 8-page scanned PDF became 1.9 MB.

**Right-click menu:** "Compress with Squeezy" on any file (Explorer, Finder's Services, Linux file managers) opens the compressor donut for the selection. The Windows 11 top-level entry is a signed package that still carries Filee's identity; it arrives with Squeezy's installer.

**Lossless** (smaller, nothing changed):

- Ctrl + drag JPEGs, PNGs or PDFs and choose **Lossless**. It writes `name-small.ext` with the same pixels, pages and metadata.
- JPEG: jpegtran (optimized tables, progressive). Without it, a JPEG can't be shrunk losslessly and the file is refused with a hint.
- PNG: oxipng; without it, ImageMagick at zlib's best.
- PDF: qpdf (object streams, recompressed streams); without it, PDFsharp saves it again.
- On Windows, Settings → Engines downloads jpegtran, oxipng and qpdf (pinned versions, SHA-256 checked). On Linux and macOS, install them with the package manager or Homebrew.
- If the result isn't smaller, the original is kept. Measured: a photo −9%, a screenshot PNG −25%; a PDF of already-compressed photos barely changes.

See [NOTES.md](NOTES.md) for how it's wired into Filee and what's left.

## Install it (Windows)

GitHub builds the installer on a Windows machine (`.github/workflows/installer.yml`) on every push to `compress-to-size` or `main`:

1. Open the repository's **Actions** tab → **Installer** → the newest run with a green check.
2. Under **Artifacts**, download **squeezy-windows** and unzip it.
3. Run `Squeezy-<version>-win-Setup.exe`. It isn't code signed yet, so SmartScreen warns: **More info** → **Run anyway**.

Squeezy installs into its own folder (`%LocalAppData%\Programs\Squeezy`, or Program Files for all users) with its own Start menu entry, settings and uninstaller, so an installed Filee stays as it is. Tagging a commit `v0.1.0` (any `v*`) also makes a GitHub release with the installer.

The installer adds **Compress with Squeezy** at the top of the Windows 11 right-click menu (Squeezy's own package, `Squeezy.ExplorerMenu`; registering it asks for administrator rights once), and under "Show more options".

## Run it

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download), then:

```bash
dotnet run --project src/Filee.App
```

A copy run this way leaves your system alone: no right-click entry, no start with Windows. To get **Compress with Squeezy** in the right-click menu, run the release build instead:

```bash
dotnet run --project src/Filee.App -c Release -p:FileeRelease=true
```

It adds the entry for all files (on Windows 11 under "Show more options"; on Windows 10 at the top) and a Send To shortcut, and starts Squeezy with Windows. Both can be turned off in Settings → General. Picking the entry opens the compressor donut for the selected files.

From a terminal, without the window:

```bash
dotnet run --project src/Filee.Cli -- convert photo.jpg scan.pdf --target-size 50KB
```

Run the tests with `dotnet test`.
