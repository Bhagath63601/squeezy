// The contract every compressor keeps (images, PDF; video, audio and Office files later): three ways to make a file
// smaller, and one rule for all of them: a result that isn't smaller is thrown away and the original stands. The job
// queue reaches these through the converters (ImageEncoder, PdfSharpConverter); the Office repacker will call them for
// the pictures inside a document.

namespace Squeezy.Core.Compression;

/// <summary>How hard a "Quality" compression goes.</summary>
public enum QualityLevel
{
    /// <summary>Hardly visible: JPEG 85, PDF pictures at 300 dpi.</summary>
    High,
    /// <summary>Fine on screen: JPEG 75, PDF pictures at 150 dpi.</summary>
    Balanced,
    /// <summary>Smallest that stays readable: JPEG 60, PDF pictures at 72 dpi.</summary>
    Small,
}

/// <summary>What one compression did to one file.</summary>
/// <param name="Output">The file written; null when the original was kept.</param>
/// <param name="Detail">How it was made ("quality 71, 1600 × 1200", "150 dpi") or why the original stands.</param>
public sealed record CompressionResult(string Source, string? Output, long BeforeBytes, long AfterBytes, bool KeptOriginal, string? Detail = null)
{
    /// <summary>Whole percent smaller than the original; 0 when the original was kept.</summary>
    public int PercentSaved => BeforeBytes > 0 && AfterBytes < BeforeBytes ? (int)Math.Round((BeforeBytes - AfterBytes) * 100.0 / BeforeBytes) : 0;

    /// <summary>
    /// The "never worse" rule: <paramref name="candidate"/> becomes <paramref name="output"/> only when it is smaller
    /// than <paramref name="source"/>; otherwise it is deleted and the result says the original was kept.
    /// </summary>
    public static CompressionResult Settle(string source, string candidate, string output, string? detail = null)
    {
        var before = new FileInfo(source).Length;
        var after = File.Exists(candidate) ? new FileInfo(candidate).Length : long.MaxValue;
        if (after >= before)
        {
            if (File.Exists(candidate))
                File.Delete(candidate);
            return new CompressionResult(source, null, before, before, KeptOriginal: true, "already small");
        }
        if (!string.Equals(Path.GetFullPath(candidate), Path.GetFullPath(output), StringComparison.Ordinal))
            File.Move(candidate, output, overwrite: true);
        return new CompressionResult(source, output, before, after, KeptOriginal: false, detail);
    }
}

/// <summary>Makes files of the kinds it handles smaller. The source is never changed.</summary>
public interface ICompressor
{
    /// <summary>Whether this compressor takes <paramref name="path"/> (by its format, not only its extension).</summary>
    bool CanHandle(string path);

    /// <summary>"Smallest, same quality": nothing a viewer can see changes; metadata goes.</summary>
    Task<CompressionResult> CompressLosslessAsync(string source, string output, CancellationToken cancellationToken = default);

    /// <summary>Fixed settings per <paramref name="level"/>.</summary>
    Task<CompressionResult> CompressQualityAsync(string source, string output, QualityLevel level, CancellationToken cancellationToken = default);

    /// <summary>
    /// The best quality that fits under <paramref name="target"/>. A source already under it is kept as it is. Throws
    /// <see cref="Conversion.ConversionRefusedException"/> ("error.over_size_limit") when even the smallest result is
    /// over, with that size in its detail, and writes nothing then.
    /// </summary>
    Task<CompressionResult> CompressToSizeAsync(string source, string output, TargetSize target, CancellationToken cancellationToken = default);
}
