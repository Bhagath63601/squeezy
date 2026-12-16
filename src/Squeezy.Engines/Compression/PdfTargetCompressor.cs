// "Compress to size" for PDFs: a ladder of picture resolutions and JPEG qualities, gentlest first, and the first rung
// whose PDF fits the limit is kept, so a PDF that fits at print quality isn't taken down to screen quality. Each rung is
// tried with the built-in compressor (PDFsharp + ImageMagick) and, when Squeezy has it, Ghostscript; the smaller wins.
// Text, fonts and vector drawings are never rasterized, so a PDF of mostly text may not get under a small limit: it is
// refused with the smallest size reached, rather than handed over broken.

using Squeezy.Core.Compression;
using Squeezy.Core.Conversion;
using Squeezy.Core.Platform;
using Squeezy.Core.Presets;
using Squeezy.Engines.Pdf;
using Squeezy.Engines.Vector;

namespace Squeezy.Engines.Compression;

public sealed class PdfTargetCompressor : ICompressor
{
    /// <summary>One step of the ladder: pictures scaled down to <see cref="Dpi"/> and saved at JPEG <see cref="Quality"/>.</summary>
    public readonly record struct Rung(int Dpi, int Quality)
    {
        public override string ToString() => $"{Dpi} dpi, JPEG {Quality}";
    }

    /// <summary>
    /// Print (300 dpi), e-book (150), screen (72), then below the named levels for tight portal limits. 36 dpi is
    /// still legible for a scanned A4 page's body text on screen; under it a scan stops being readable.
    /// </summary>
    public static readonly IReadOnlyList<Rung> Ladder =
    [
        new(300, 85), new(200, 75), new(150, 65), new(110, 55), new(72, 50), new(50, 40), new(36, 30),
    ];

    private static readonly IReadOnlyDictionary<QualityLevel, Rung> Levels = new Dictionary<QualityLevel, Rung>
    {
        [QualityLevel.High] = new(300, 85),
        [QualityLevel.Balanced] = new(150, 65),
        [QualityLevel.Small] = new(72, 50),
    };

    private readonly string? _ghostscript;
    private readonly bool _keepMetadata;

    /// <param name="ghostscript">Ghostscript to try beside the built-in compressor; null for the built-in one alone.</param>
    public PdfTargetCompressor(string? ghostscript = null, bool keepMetadata = false)
    {
        _ghostscript = ghostscript;
        _keepMetadata = keepMetadata;
    }

    /// <summary>With Squeezy's Ghostscript when it is installed.</summary>
    public static PdfTargetCompressor WithInstalledEngines(bool keepMetadata = false) => new(GhostscriptConverter.Locate(), keepMetadata);

    public bool CanHandle(string path)
    {
        if (!File.Exists(path))
            return false;
        Span<byte> head = stackalloc byte[5];
        using var stream = File.OpenRead(path);
        return stream.Read(head) == 5 && head.SequenceEqual("%PDF-"u8);
    }

    public async Task<CompressionResult> CompressLosslessAsync(string source, string output, CancellationToken cancellationToken = default)
    {
        // Pictures stay as they are: only streams deflated at the highest level, thumbnails and private data dropped.
        var scratch = Scratch();
        try
        {
            var candidate = Path.Combine(scratch, "lossless.pdf");
            await Task.Run(() =>
            {
                using var document = PdfSharpConverter.OpenForChanges(source, cancellationToken);
                PdfCompressor.Compress(document, dpi: 300, quality: 100, _keepMetadata, cancellationToken, pictures: false);
                PdfSharpConverter.SaveDated(document, candidate);
            }, cancellationToken);
            return CompressionResult.Settle(source, candidate, output, "lossless");
        }
        finally
        {
            TryDelete(scratch);
        }
    }

    public async Task<CompressionResult> CompressQualityAsync(string source, string output, QualityLevel level, CancellationToken cancellationToken = default)
    {
        var scratch = Scratch();
        try
        {
            var rung = Levels[level];
            var best = await TryRungAsync(source, rung, scratch, cancellationToken);
            return CompressionResult.Settle(source, best, output, rung.ToString());
        }
        finally
        {
            TryDelete(scratch);
        }
    }

    public async Task<CompressionResult> CompressToSizeAsync(string source, string output, TargetSize target, CancellationToken cancellationToken = default)
    {
        var before = new FileInfo(source).Length;
        if (before <= target.Bytes)
            return new CompressionResult(source, null, before, before, KeptOriginal: true, "already under " + target);
        var scratch = Scratch();
        try
        {
            var (path, rung) = await FitAsync(source, target.Bytes, scratch, cancellationToken);
            return CompressionResult.Settle(source, path, output, rung.ToString());
        }
        finally
        {
            TryDelete(scratch);
        }
    }

    /// <summary>
    /// The first rung of <see cref="Ladder"/> whose PDF is at most <paramref name="limit"/> bytes, written in
    /// <paramref name="scratch"/>. Refuses ("error.over_size_limit") when even the last rung is over, with that size.
    /// </summary>
    public async Task<(string Path, Rung Rung)> FitAsync(string source, long limit, string scratch, CancellationToken cancellationToken)
    {
        var smallest = long.MaxValue;
        foreach (var rung in Ladder)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var candidate = await TryRungAsync(source, rung, scratch, cancellationToken);
            var size = new FileInfo(candidate).Length;
            if (size <= limit)
                return (candidate, rung);
            smallest = Math.Min(smallest, size);
            TryDelete(candidate);
        }
        throw new ConversionRefusedException("error.over_size_limit", SizeLimit.Describe(smallest, limit, image: true)); // in KB under 1 MB, as for pictures
    }

    /// <summary>The smaller of the built-in and Ghostscript PDFs at <paramref name="rung"/>; the other is deleted.</summary>
    private async Task<string> TryRungAsync(string source, Rung rung, string scratch, CancellationToken cancellationToken)
    {
        var stem = Path.Combine(scratch, $"{rung.Dpi}-{rung.Quality}");
        var candidates = new List<string>();
        Exception? failure = null;
        try
        {
            var builtIn = stem + "-squeezy.pdf";
            await Task.Run(() =>
            {
                using var document = PdfSharpConverter.OpenForChanges(source, cancellationToken);
                PdfCompressor.Compress(document, rung.Dpi, rung.Quality, _keepMetadata, cancellationToken);
                PdfSharpConverter.SaveDated(document, builtIn);
            }, cancellationToken);
            candidates.Add(builtIn);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && _ghostscript is not null)
        {
            failure = ex; // Ghostscript may still manage
        }

        if (_ghostscript is not null)
        {
            var rewritten = stem + "-gs.pdf";
            try
            {
                await GhostscriptConverter.CompressPdfAtAsync(_ghostscript, source, rewritten, rung.Dpi, scratch, cancellationToken);
                candidates.Add(rewritten);
            }
            catch (Exception) when (candidates.Count > 0 && !cancellationToken.IsCancellationRequested)
            {
                // The built-in result stands.
            }
            catch (Exception) when (failure is not null && !cancellationToken.IsCancellationRequested)
            {
                throw failure;
            }
        }

        var best = candidates.MinBy(path => new FileInfo(path).Length)!;
        foreach (var other in candidates.Where(path => path != best))
            TryDelete(other);
        return best;
    }

    private static string Scratch()
    {
        // Squeezy's own work folder, which only this user can open (/tmp is shared by every user).
        var path = Path.Combine(WorkFolders.Root, "compress", Guid.NewGuid().ToString("N")[..12]);
        Directory.CreateDirectory(path);
        return path;
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (Directory.Exists(path))
                Directory.Delete(path, recursive: true);
            else if (File.Exists(path))
                File.Delete(path);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
