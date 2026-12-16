# Changelog

What changed in each version of Squeezy, for the people using it.

Add a `## <version>` section before tagging a release. Start it with an `<!-- update -->` block (hidden on GitHub):
the app's update notice shows its level and its one-line summaries in the user's language (a line per change; a
language without lines shows the English ones).

- `required`: wrong or lost results, security, Squeezy not starting. The card shows every time Squeezy starts.
- `recommended`: bug fixes. The card shows once per version.
- `optional`: new features only. No card, the sidebar button only.

## Unreleased

Rename this heading to the version number when you release it.

<!-- update
level: recommended
en: The program is now Squeezy.exe, and Task Manager shows it as Squeezy
-->

- **Squeezy.exe:** the program file and every part of the code are now named Squeezy. Setup updates an installed
  0.1.0 in place: it closes the running copy and replaces it.

## 0.1.0

<!-- update
level: optional
en: Compress to size: pick a target like 50 KB and get the best quality that fits
en: Lossless: smaller JPEG, PNG and PDF files with nothing changed
en: Results show the sizes before and after, with Undo
-->

The first version of Squeezy.

- **Compress to size:** Ctrl + drag images or PDFs, drop them on **Compress to size** and pick a target (50 KB,
  100 KB, 500 KB, 1 MB, 2 MB, 10 MB, 25 MB or any size). Squeezy finds the best quality under it and writes
  `name-small.ext` next to the original.
- **Lossless:** makes JPEG, PNG and PDF files smaller without changing a pixel, page or tag, with jpegtran, oxipng
  and qpdf (downloaded from Settings → Engines).
- **Two donuts:** Ctrl + drag opens the compressor donut, Ctrl + Shift + drag the converter donut.
- **Results:** a pop-up shows the sizes before and after, with Undo.
- **Right-click menu:** Compress with Squeezy in Explorer, also at the top of the Windows 11 menu.
- **Never bigger:** if a result isn't smaller, you get the original back.
- **Installer:** Squeezy's own Windows Setup, with its own folders and settings.
