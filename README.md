<p align="center"><img src="src/Squeezy.App/Assets/Icons/squeezy.png" width="112" alt="Squeezy logo"></p>

<h1 align="center">Squeezy</h1>

<p align="center">Drag files, pick a size like <b>under 50 KB</b>, and Squeezy finds the best quality that fits.</p>

<p align="center"><a href="https://github.com/Bhagath63601/squeezy/releases/latest"><img src="https://img.shields.io/github/v/release/Bhagath63601/squeezy?label=release" alt="Latest release"></a> <img src="https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D4" alt="Windows 10 and 11"> <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-green" alt="MIT license"></a></p>

<p align="center"><a href="https://github.com/Bhagath63601/squeezy/releases/latest"><b>Download for Windows</b></a> · <a href="motion/promo/squeezy-promo-landscape.mp4"><b>Watch the 30-second video</b></a></p>

<p align="center"><a href="motion/promo/squeezy-promo-landscape.mp4"><img src="motion/promo/squeezy-promo-preview.webp" width="800" alt="Squeezy in action: Ctrl + drag a photo onto the compressor donut, pick 50 KB, and it comes out 99% smaller; add Shift for the converter donut"></a></p>
<p align="center"><sub>Click the preview to watch the full video with sound.</sub></p>

Squeezy is a drag-and-drop file compressor for Windows. Hold **Ctrl** and drag photos or PDFs from Explorer, and a donut menu opens at your cursor. Drop them on a slice and Squeezy writes a smaller copy, `name-small.jpg` or `name-small.pdf`, next to the original.

## What it does

- **Compress to size:** asks for a target (50 KB, 100 KB, 500 KB, 1 MB, 2 MB, 10 MB, 25 MB or any size you type) and finds the best quality under it. A 4.3 MB photo came out at 49 KB; a 24.6 MB scanned PDF at 1.9 MB.
- **Lossless:** makes JPEG, PNG and PDF files smaller without changing a pixel, page or tag, using jpegtran, oxipng and qpdf.
- **Compress image, PDF, video or audio** at a set quality, plus Half size, Remove metadata and Zip.
- **Never worse:** if the result isn't smaller, you get the original back.
- **Results with Undo:** a pop-up shows the sizes before and after, like "4.3 MB → 49 KB · 99% smaller". Undo moves the new files to the Recycle Bin.
- **Converters too:** **Ctrl + Shift + drag** opens a second donut with converters (PDF → Word, image → PNG and many more).
- **Right-click menu:** **Compress with Squeezy** on any file in Explorer.

## Install

1. Download `Squeezy-<version>-win-Setup.exe` from the [latest release](https://github.com/Bhagath63601/squeezy/releases/latest).
2. Run it. The installer isn't code-signed yet, so Windows SmartScreen warns you: click **More info**, then **Run anyway**.

Squeezy runs in the system tray. It installs into its own folder with its own settings.

Some tools download the first time you need them, such as Ghostscript for PDFs or FFmpeg for video. You can also get them in **Settings → Engines**.

## How to use it

| Hold, then drag files | What opens |
| --- | --- |
| **Ctrl** | The compressor donut: Compress to size, Lossless, Compress image / PDF / video / audio, Half size, Remove metadata, Zip |
| **Ctrl + Shift** | The converter donut: converters and tools for those files |

Or right-click files in Explorer and choose **Compress with Squeezy**. On Windows 11 it's under **Show more options**; Setup can also add it to the top of the menu, which asks for administrator rights once.

Both gestures can be changed in **Settings → Triggers**.

## Engines

| File type | Lossless | Smaller, at a quality or size |
| --- | --- | --- |
| JPEG | jpegtran | ImageMagick |
| PNG | oxipng | ImageMagick |
| WebP and other images | - | ImageMagick |
| PDF | qpdf | Built-in, plus Ghostscript if installed |
| Video, audio | - | FFmpeg |

Engines under copyleft licenses (Ghostscript AGPL, FFmpeg builds with GPL parts) are downloaded when first needed and run as separate programs, never bundled.

## Roadmap

- A drop window, for people who'd rather not use the Ctrl + drag gesture.
- mozjpeg, pngquant and cwebp for smaller lossy images.
- Office files: shrink their embedded images.
- Code signing, so SmartScreen stops warning.

## Build from source

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download), then:

```bash
git clone https://github.com/Bhagath63601/squeezy.git
cd squeezy
dotnet run --project src/Squeezy.App
```

A copy run this way leaves your system alone: no right-click entry and no start with Windows. To get those, run the release build instead:

```bash
dotnet run --project src/Squeezy.App -c Release -p:SqueezyRelease=true
```

From a terminal, without the window:

```bash
dotnet run --project src/Squeezy.Cli -- convert photo.jpg scan.pdf --target-size 50KB
```

Run the tests with `dotnet test`.

**Installer:** the **Installer** workflow (`.github/workflows/installer.yml`) builds it on a Windows machine on every push to `main`. Its runs keep the installer under **Artifacts**. To release a version, publish a release on GitHub (**Releases → Draft a new release**, with a new tag like `v0.1.1`). The workflow then builds the installer and attaches it to that release. Set the same version in `Directory.Build.props` first.

## Contributing

Squeezy is young (0.1), so bug reports and ideas help a lot. [Open an issue](https://github.com/Bhagath63601/squeezy/issues/new/choose) with the file type, its size and the target you picked. Pull requests are welcome too; [CONTRIBUTING.md](CONTRIBUTING.md) explains how the code is laid out. Please report security problems privately, as [SECURITY.md](SECURITY.md) says.

## Credits and license

Squeezy is released under the [MIT license](LICENSE).

Its gesture menu, engine downloader and converters come from [Filee](https://github.com/KnifeLemon/Filee) by KnifeLemon, used under the MIT license ([LICENSE-Filee](LICENSE-Filee)). Thank you!
