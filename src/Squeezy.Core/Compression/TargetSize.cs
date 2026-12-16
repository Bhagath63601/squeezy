// "Compress to size": the limits a drop can be asked to fit (an exam portal's 50 KB photo, a 2 MB form upload, a 25 MB
// e-mail), how they read and how they are written. Sizes are in units of 1,000 bytes, as Squeezy shows sizes everywhere:
// a portal that counts 1,024 bytes to the KB accepts a file that fits here with room to spare.

using System.Globalization;
using System.Text.RegularExpressions;

namespace Squeezy.Core.Compression;

/// <summary>A size a compressed file has to fit under, in bytes.</summary>
public readonly partial record struct TargetSize(long Bytes)
{
    /// <summary>The smallest target accepted: below it no picture or PDF stays readable.</summary>
    public const long MinimumBytes = 5_000;

    /// <summary>The largest target accepted (2 GB): far above any upload limit.</summary>
    public const long MaximumBytes = 2_000_000_000;

    /// <summary>
    /// The targets the window offers, smallest first: the limits people meet most (exam signature and photo, forms,
    /// chat apps, e-mail). Anything else is typed as a custom size.
    /// </summary>
    public static readonly IReadOnlyList<TargetSize> Common =
    [
        new(20_000), new(50_000), new(100_000), new(200_000), new(500_000),
        new(1_000_000), new(2_000_000), new(5_000_000), new(10_000_000), new(25_000_000),
    ];

    /// <summary>What the window starts with: the exam-photo limit, the most asked for.</summary>
    public static TargetSize Default => new(50_000);

    /// <summary>The limit in megabytes of 1,000,000 bytes, as presets store size limits.</summary>
    public double Megabytes => Bytes / 1_000_000.0;

    /// <summary>The target from a preset's megabytes, to the nearest byte.</summary>
    public static TargetSize FromMegabytes(double megabytes) => new((long)Math.Round(megabytes * 1_000_000, MidpointRounding.AwayFromZero));

    /// <summary>"50 KB", "1.5 MB", "25 MB": whole numbers where they are whole.</summary>
    public override string ToString() => Bytes >= 1_000_000
        ? string.Create(CultureInfo.InvariantCulture, $"{Bytes / 1e6:0.##} MB")
        : string.Create(CultureInfo.InvariantCulture, $"{Bytes / 1e3:0.##} KB");

    /// <summary>
    /// Reads a size as people type it: "50KB", "50 kb", "1.5 MB", "2m", "800k", "300000" (bytes), with a comma or a
    /// point for decimals. Null when it isn't a size or lies outside <see cref="MinimumBytes"/>–<see cref="MaximumBytes"/>.
    /// </summary>
    public static TargetSize? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;
        var match = SizePattern().Match(text.Trim());
        if (!match.Success)
            return null;
        var number = match.Groups["number"].Value.Replace(',', '.');
        if (!double.TryParse(number, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value) || value <= 0)
            return null;
        var multiplier = match.Groups["unit"].Value.ToUpperInvariant() switch
        {
            "" or "B" => 1d,
            "K" or "KB" => 1e3,
            "M" or "MB" => 1e6,
            "G" or "GB" => 1e9,
            _ => 0d,
        };
        var bytes = Math.Round(value * multiplier, MidpointRounding.AwayFromZero);
        return bytes is >= MinimumBytes and <= MaximumBytes ? new TargetSize((long)bytes) : null;
    }

    [GeneratedRegex(@"^(?<number>\d+(?:[.,]\d+)?)\s*(?<unit>[kmgb]b?)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SizePattern();
}
