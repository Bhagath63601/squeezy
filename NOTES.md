# Fork notes: compress to size

This fork of [Filee](https://github.com/KnifeLemon/Filee) (MIT) adds **"Compress to size"**: drop pictures or PDFs on
the donut or the Home drop zone, pick a limit such as **Under 50 KB**, and each file comes out at the best quality that
fits, saved next to the original as `name-small.ext`. It is the MVP of the build plan "a Filee-style file compressor"
(images and PDFs first).

## Where things live in Filee

| Part | Where | What it does |
| --- | --- | --- |
| Gesture and donut | `src/Filee.App/Services/RadialController.cs`, `Controls/DonutMenu.cs` | Opens at the cursor; a drop on a slice runs a preset. "Ask every time" windows are opened here before a job starts. |
| Presets and donut layouts | `src/Filee.Core/Presets/BuiltInData.cs` | Built-in presets (`CreatePresets`) and donut faces (`CreateProfiles`). |
| Library migrations | `src/Filee.Core/Settings/UserDataStore.cs` (`ApplyToLibrary`) | Adds new built-in presets to existing libraries, keyed by `AppSettings.CurrentSchemaVersion`. |
| Job queue | `src/Filee.Core/Conversion/JobQueue.cs` | Plans a route of converter steps per file, runs it, names outputs (`OutputPathResolver`), applies "Only if smaller" and checks size limits (`SizeLimit.Check`). |
| Picture encoding | `src/Filee.Engines/Magick/ImageEncoder.cs` | ImageMagick writes; `FitToSize` / `Fit` fit a picture under a limit. |
| PDF → PDF | `src/Filee.Engines/Pdf/PdfSharpConverter.cs`, `PdfCompressor.cs` | PDFsharp + ImageMagick re-encode pictures per level; Ghostscript is tried beside it when installed. |
| Engines downloaded on demand | `src/Filee.Engines/Infrastructure/engines.json`, `EngineInstaller.cs` | Pinned downloads for FFmpeg, Ghostscript and the rest. |
| Strings | `src/Filee.App/Assets/i18n/*.json` | Every language must have exactly the English keys (`LocalizationTests`). |
| Shared presets (gallery) | `src/Filee.Core/Gallery/SharedPresetRules.cs`, `SharedPresetVersions.cs` | Allow-list of preset fields; a new field must be added there with the version that reads it. |

## What this fork adds

| Piece | File |
| --- | --- |
| Target sizes: the common limits, parsing "50KB" / "1.5 MB", labels | `src/Filee.Core/Compression/TargetSize.cs` |
| Binary search for the highest quality that fits, and the shrink step | `src/Filee.Core/Compression/QualitySearch.cs` |
| `ICompressor` (`CanHandle`, `CompressLosslessAsync`, `CompressQualityAsync`, `CompressToSizeAsync`) and `CompressionResult` with the "never worse" rule | `src/Filee.Core/Compression/ICompressor.cs` |
| The preset's per-drop logic (which files, `Apply`, the last size used) | `src/Filee.Core/Presets/AskedTargetSize.cs` |
| `Preset.AskTargetSize`, `PdfOptions.MaxSizeMb`, `ImageOptions.FitMinLongEdge` / `FitMinQuality` | `src/Filee.Core/Presets/Preset.cs` |
| Image fitting by binary search, then 10–50% smaller steps, PNG palette before shrinking | `ImageEncoder.FitToSize` / `Fit` |
| `ImageCompressor` (JPEG, PNG, WebP) | `src/Filee.Engines/Compression/ImageCompressor.cs` |
| `PdfTargetCompressor`: a ladder 300 → 200 → 150 → 110 → 72 → 50 → 36 dpi, built-in and Ghostscript per rung, gentlest that fits wins | `src/Filee.Engines/Compression/PdfTargetCompressor.cs` |
| "Target size" window | `src/Filee.App/Views/AskTargetSizeWindow.axaml`, `ViewModels/AskTargetSizeViewModel.cs` |
| `--target-size 50KB` on the command line | `src/Filee.Cli/CliOptions.cs`, `Cli.cs` |

## How a drop runs

1. The donut's first slice on the images and PDF donuts is **Compress to size** (`compress-to-size`).
2. `RadialController` sees `AskTargetSize` and opens the window, which starts at the size used last (50 KB in a new
   install). The common sizes are buttons; any size from 5 KB to 2 GB can be typed.
3. `AskedTargetSize.Apply` turns the size into `Image.MaxSizeMb` and `Pdf.MaxSizeMb` for that job.
4. The job queue runs the usual same-format route. Pictures: metadata dropped (the colour profile kept), then the
   highest JPEG/WebP quality from 92 down to 30 that fits, found in about 7 encodes; if 30 is still too big, the sides
   shrink and the search runs again, down to a 96 px long edge. PDFs: the ladder above.
5. "Only if smaller" keeps the original when the result isn't smaller, so a file already under the size is left alone.
   A file that can't fit fails with the smallest size reached ("61.2 KB > 50 KB"), and nothing is written for it.

Sizes count 1,000 bytes to the KB, as Filee shows sizes everywhere. A portal that counts 1,024 gets a file with room to
spare.

## Measured

| Input | Target | Result | Time |
| --- | --- | --- | --- |
| 4.3 MB photo, 4032 × 3024 | 50 KB | 49.2 KB, 1150 × 863, JPEG quality 34 | 2.6 s |
| 24.6 MB scanned PDF, 8 pages A4 at 300 dpi | 2 MB | 1.92 MB, 8 pages | 5.8 s |

Synthetic test files (generated, not real photos or scans), on a cloud Linux container with Ghostscript 10.02 installed.

## Not done yet

- Rename and own icon: the code still says Filee. The MIT license covers the code, not the name, so do this before
  publishing a build.
- Translations: the new strings are English in every language file.
- Lossless JPEG (jpegtran), mozjpeg, oxipng, pngquant and qpdf from the plan's engine table: v1 uses ImageMagick,
  PDFsharp and Ghostscript, which Filee already ships or downloads.
- The results panel with before / after / percent saved and Undo: Filee's toast and Home → Recent show results today.
- Video, audio and Office files (Phase 2).
