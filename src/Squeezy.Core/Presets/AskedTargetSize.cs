// "Compress to size": which drops ask for a target size, which dropped files it applies to, and the preset as it runs
// once a size is chosen. The window itself is Squeezy.App's AskTargetSizeWindow; the fitting is the engines' (ImageEncoder
// for pictures, PdfTargetCompressor for PDFs).

using Squeezy.Core.Compression;
using Squeezy.Core.Formats;

namespace Squeezy.Core.Presets;

public static class AskedTargetSize
{
    /// <summary>The built-in preset that asks for a target size on every drop.</summary>
    public const string PresetId = "compress-to-size";

    /// <summary>
    /// Picture formats fitted to a size: the lossy ones by their quality, then their pixels; PNG, GIF, BMP and TIFF by
    /// their pixels (and PNG's colours) alone. Others (RAW, HEIC, SVG) convert as the preset says and are then checked.
    /// </summary>
    public static readonly IReadOnlySet<string> ImageFormats =
        new HashSet<string>(["jpg", "png", "webp", "avif", "jxl", "gif", "bmp", "tiff"], StringComparer.Ordinal);

    /// <summary>The preset asks for a target size on drop. Not a merge or a tool: those make one result of many.</summary>
    public static bool Asks(Preset preset) =>
        preset.AskTargetSize && !preset.IsGroup && !preset.IsTool
        && !preset.JoinsIntoOneMedia && !preset.EncodesFrameSequence && !preset.JoinsImages
        && !(preset.TargetFormat == "pdf" && preset.Pdf.MergeIntoSingle);

    /// <summary>Whether a target size applies to <paramref name="path"/>: a picture or a PDF that keeps its kind.</summary>
    public static bool Applies(Preset preset, string path)
    {
        if (FormatRegistry.Detect(path) is not { } source)
            return false;
        var target = preset.TargetFormat == BuiltInData.SameAsSource ? source.Id : preset.TargetFormat;
        return (source.Category, target) switch
        {
            (FormatCategory.Pdf, "pdf") => true,
            (FormatCategory.Image, _) => ImageFormats.Contains(target),
            _ => false,
        };
    }

    /// <summary>
    /// The preset as it runs for one drop: every picture and PDF kept under <paramref name="target"/>, and no asking
    /// again (a retry from history fits to the same size). A copy; the saved preset is left alone.
    /// </summary>
    public static Preset Apply(Preset preset, TargetSize target)
    {
        var copy = preset.Clone();
        copy.Image.MaxSizeMb = target.Megabytes;
        copy.Image.MinSizeMb = 0;
        copy.Pdf.MaxSizeMb = target.Megabytes;
        // The ladder starts at the gentlest level; a PDF that already fits there keeps print quality.
        if (copy.Pdf.Compression == PdfCompression.None)
            copy.Pdf.Compression = PdfCompression.Print;
        copy.AskTargetSize = false;
        copy.AskCompression = false;
        return copy;
    }

    /// <summary>The target a preset was last run with, for the window to start from; the default when it has none.</summary>
    public static TargetSize LastOf(Preset preset) =>
        preset.Image.MaxSizeMb > 0 ? TargetSize.FromMegabytes(preset.Image.MaxSizeMb)
        : preset.Pdf.MaxSizeMb > 0 ? TargetSize.FromMegabytes(preset.Pdf.MaxSizeMb)
        : TargetSize.Default;
}
