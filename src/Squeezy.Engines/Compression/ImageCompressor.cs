// "Compress to size" for pictures, file to file: a JPEG, PNG or WebP stays in its own format, turned the way it looks
// (EXIF orientation applied) and without its metadata, except the colour profile. The fitting itself is
// ImageEncoder.Fit, shared with every preset that has a size limit.

using Squeezy.Core.Compression;
using Squeezy.Engines.Magick;
using ImageMagick;

namespace Squeezy.Engines.Compression;

public sealed class ImageCompressor : ICompressor
{
    /// <summary>The lowest JPEG / WebP quality before a picture is made smaller: photos still read well at 30.</summary>
    public const int LowestQuality = 30;

    /// <summary>A picture is never fitted below this long edge: under it nobody recognizes a face.</summary>
    public const int SmallestLongEdge = 96;

    private static readonly IReadOnlyDictionary<MagickFormat, MagickFormat> Writes = new Dictionary<MagickFormat, MagickFormat>
    {
        [MagickFormat.Jpeg] = MagickFormat.Jpeg,
        [MagickFormat.Jpg] = MagickFormat.Jpeg,
        [MagickFormat.Png] = MagickFormat.Png,
        [MagickFormat.WebP] = MagickFormat.WebP,
    };

    private static readonly IReadOnlyDictionary<QualityLevel, int> Qualities = new Dictionary<QualityLevel, int>
    {
        [QualityLevel.High] = 85,
        [QualityLevel.Balanced] = 75,
        [QualityLevel.Small] = 60,
    };

    public bool CanHandle(string path) => FormatOf(path) is not null;

    public Task<CompressionResult> CompressLosslessAsync(string source, string output, CancellationToken cancellationToken = default) =>
        Task.Run(() =>
        {
            // PNG: the best zlib level and filters; JPEG and WebP have no lossless re-save here, so they are only
            // stripped of their metadata at their own quality, which the "never worse" rule then judges.
            var format = FormatOf(source) ?? throw new NotSupportedException(Path.GetExtension(source));
            using var image = Load(source);
            if (format == MagickFormat.Png)
            {
                image.Settings.SetDefine(MagickFormat.Png, "compression-level", "9");
                image.Settings.SetDefine(MagickFormat.Png, "compression-filter", "5");
            }
            var candidate = output + ".part";
            image.Write(candidate, format);
            return CompressionResult.Settle(source, candidate, output, "metadata removed");
        }, cancellationToken);

    public Task<CompressionResult> CompressQualityAsync(string source, string output, QualityLevel level, CancellationToken cancellationToken = default) =>
        Task.Run(() =>
        {
            var format = FormatOf(source) ?? throw new NotSupportedException(Path.GetExtension(source));
            using var image = Load(source);
            var quality = Qualities[level];
            // A JPEG already saved below the level stays at its own quality: saving it higher only adds bytes.
            if (image.Quality is > 0 and <= 100)
                quality = Math.Min(quality, (int)image.Quality);
            image.Quality = (uint)quality;
            var candidate = output + ".part";
            image.Write(candidate, format);
            return CompressionResult.Settle(source, candidate, output, $"quality {quality}");
        }, cancellationToken);

    public Task<CompressionResult> CompressToSizeAsync(string source, string output, TargetSize target, CancellationToken cancellationToken = default) =>
        Task.Run(() =>
        {
            var format = FormatOf(source) ?? throw new NotSupportedException(Path.GetExtension(source));
            var before = new FileInfo(source).Length;
            if (before <= target.Bytes)
                return new CompressionResult(source, null, before, before, KeptOriginal: true, "already under " + target);
            using var image = Load(source);
            // Start the search at the picture's own quality (a JPEG saved at 80 never comes back at 92), else at 92.
            image.Quality = image.Quality is > 0 and <= 100 ? Math.Min(image.Quality, 92u) : 92u;
            var candidate = output + ".part";
            try
            {
                using var fitted = ImageEncoder.Fit(image, candidate, format, target.Bytes, LowestQuality, SmallestLongEdge);
                var detail = ImageEncoder.IsLossy(format)
                    ? $"quality {fitted.Quality}, {fitted.Width} × {fitted.Height}"
                    : $"{fitted.Width} × {fitted.Height}";
                return CompressionResult.Settle(source, candidate, output, detail);
            }
            catch
            {
                if (File.Exists(candidate))
                    File.Delete(candidate);
                throw;
            }
        }, cancellationToken);

    /// <summary>The format a picture is written back in, by its content; null for one this compressor doesn't take.</summary>
    private static MagickFormat? FormatOf(string path)
    {
        try
        {
            var info = new MagickImageInfo(path);
            return Writes.TryGetValue(info.Format, out var format) ? format : null;
        }
        catch (MagickException)
        {
            return null;
        }
    }

    /// <summary>The picture turned the way it looks, without metadata but with its colour profile.</summary>
    private static MagickImage Load(string path)
    {
        var image = new MagickImage(path);
        image.AutoOrient();
        var profile = image.GetColorProfile();
        image.Strip();
        if (profile is not null)
            image.SetProfile(profile);
        if (image.Depth > 8)
            image.Depth = 8;
        return image;
    }
}
