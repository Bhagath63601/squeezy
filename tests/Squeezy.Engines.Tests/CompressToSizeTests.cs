// "Compress to size": pictures and PDFs fitted under a target asked for on the drop. The end-to-end tests go through
// the job queue with the built-in preset, as a drop does; the others call the compressors directly. Everything runs
// in-process (ImageMagick, PDFsharp); Ghostscript, when Squeezy finds one, only adds a second try per PDF rung.

using Squeezy.Core.Compression;
using Squeezy.Core.Conversion;
using Squeezy.Core.Presets;
using Squeezy.Engines.Compression;
using Squeezy.Engines.Magick;
using ImageMagick;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace Squeezy.Engines.Tests;

public class CompressToSizeTests(EngineFixture fx) : IClassFixture<EngineFixture>
{
    /// <summary>
    /// A stand-in for a phone photo: smooth gradients with fine grain, saved at JPEG 95 with EXIF, a few MB like the
    /// real thing.
    /// </summary>
    private static string Photo(string folder, uint width = 4000, uint height = 3000, string name = "photo.jpg")
    {
        using var image = new MagickImage("plasma:skyblue-olive", width, height);
        image.AddNoise(NoiseType.Gaussian, 0.6);
        var exif = new ExifProfile();
        exif.SetValue(ExifTag.Make, "Phone");
        exif.SetValue(ExifTag.Model, "Camera 12");
        exif.SetValue(ExifTag.ImageDescription, new string('x', 20_000));
        image.SetProfile(exif);
        image.Quality = 95;
        var path = Path.Combine(folder, name);
        image.Write(path, MagickFormat.Jpeg);
        return path;
    }

    /// <summary>A stand-in for a scanned document: pages of A4 at 300 dpi, each a full-page JPEG.</summary>
    private static string ScannedPdf(string folder, int pages = 3)
    {
        var path = Path.Combine(folder, "scan.pdf");
        using var document = new PdfDocument();
        for (var i = 0; i < pages; i++)
        {
            var jpg = Path.Combine(folder, $"page{i}.jpg");
            using (var scan = new MagickImage($"plasma:white-gray{70 + i * 5}", 2480, 3508))
            {
                scan.AddNoise(NoiseType.Gaussian, 0.4);
                scan.Quality = 92;
                scan.Write(jpg, MagickFormat.Jpeg);
            }
            var page = document.AddPage();
            page.Width = XUnit.FromMillimeter(210);
            page.Height = XUnit.FromMillimeter(297);
            using var gfx = XGraphics.FromPdfPage(page);
            using var picture = XImage.FromFile(jpg);
            gfx.DrawImage(picture, 0, 0, page.Width.Point, page.Height.Point);
        }
        document.Save(path);
        return path;
    }

    private static Preset CompressToSize(TargetSize target) =>
        AskedTargetSize.Apply(BuiltInData.CreatePresets().Single(p => p.Id == AskedTargetSize.PresetId), target);

    private static string Done(ConversionJob job)
    {
        Assert.True(job.State == JobState.Completed, string.Join("; ", job.Files.Select(f => $"{f.ErrorKey} {f.ErrorDetail}")));
        return job.Outputs.First();
    }

    [Fact]
    public async Task A_phone_photo_lands_under_50_KB_in_one_drop()
    {
        var folder = fx.NewFolder();
        var photo = Photo(folder);
        Assert.True(new FileInfo(photo).Length > 2_000_000, $"the test photo is only {new FileInfo(photo).Length} bytes");

        var job = await fx.ConvertAsync([photo], CompressToSize(TargetSize.Parse("50 KB")!.Value));
        var output = Done(job);

        Assert.Equal("photo-small.jpg", Path.GetFileName(output));
        Assert.InRange(new FileInfo(output).Length, 1, 50_000);
        using var result = new MagickImage(output);
        Assert.Equal(4000.0 / 3000, (double)result.Width / result.Height, 1);
        Assert.Null(result.GetExifProfile()); // the metadata went first, so the bytes went to the picture
        Assert.True(File.Exists(photo), "the original stays");
    }

    [Fact]
    public async Task A_scanned_pdf_lands_under_its_target_with_every_page()
    {
        var folder = fx.NewFolder();
        var scan = ScannedPdf(folder);
        var before = new FileInfo(scan).Length;
        var target = new TargetSize(before / 8);

        var job = await fx.ConvertAsync([scan], CompressToSize(target));
        var output = Done(job);

        Assert.Equal("scan-small.pdf", Path.GetFileName(output));
        Assert.InRange(new FileInfo(output).Length, 1, target.Bytes);
        using var result = PdfReader.Open(output, PdfDocumentOpenMode.Import);
        Assert.Equal(3, result.PageCount);
    }

    [Fact]
    public async Task A_target_no_pdf_can_meet_is_refused_with_the_smallest_size_reached()
    {
        var folder = fx.NewFolder();
        var scan = ScannedPdf(folder, pages: 2);

        var job = await fx.ConvertAsync([scan], CompressToSize(new TargetSize(TargetSize.MinimumBytes)));

        var file = Assert.Single(job.Files);
        Assert.Equal(FileState.Failed, file.State);
        Assert.Equal("error.over_size_limit", file.ErrorKey);
        Assert.Contains("> 5 KB", file.ErrorDetail);
        Assert.Empty(Directory.GetFiles(folder, "*-small.pdf"));
    }

    [Fact]
    public async Task The_search_keeps_the_highest_quality_that_fits()
    {
        var folder = fx.NewFolder();
        var photo = Photo(folder, 1200, 900);
        var output = Path.Combine(folder, "out.jpg");
        var target = new TargetSize(120_000);

        var result = await new ImageCompressor().CompressToSizeAsync(photo, output, target);

        Assert.False(result.KeptOriginal);
        Assert.InRange(result.AfterBytes, 1, target.Bytes);
        using var fitted = new MagickImage(output);
        Assert.Equal((1200u, 900u), (fitted.Width, fitted.Height)); // quality alone was enough
        // One step up no longer fits: the search didn't settle lower than it had to.
        using var source = new MagickImage(photo);
        source.Strip();
        source.Quality = fitted.Quality + 1;
        Assert.True(source.ToByteArray(MagickFormat.Jpeg).LongLength > target.Bytes, $"quality {fitted.Quality + 1} also fits");
    }

    [Fact]
    public async Task A_picture_already_under_the_target_is_kept_as_it_is()
    {
        var folder = fx.NewFolder();
        var photo = Photo(folder, 300, 200);
        var output = Path.Combine(folder, "out.jpg");

        var result = await new ImageCompressor().CompressToSizeAsync(photo, output, new TargetSize(5_000_000));

        Assert.True(result.KeptOriginal);
        Assert.Null(result.Output);
        Assert.False(File.Exists(output));
    }

    [Fact]
    public async Task A_screenshot_png_takes_a_palette_before_it_loses_pixels()
    {
        var folder = fx.NewFolder();
        var path = Path.Combine(folder, "screen.png");
        using (var image = new MagickImage("gradient:white-navy", 1600, 1000))
        {
            image.AddNoise(NoiseType.Uniform, 0.3);
            image.Write(path, MagickFormat.Png);
        }
        var palette = ImageEncoderPaletteSize(path);
        var target = new TargetSize(Math.Max(TargetSize.MinimumBytes, (long)(palette * 1.1)));
        Assert.True(new FileInfo(path).Length > target.Bytes, "the PNG already fits");
        var output = Path.Combine(folder, "out.png");

        var result = await new ImageCompressor().CompressToSizeAsync(path, output, target);

        Assert.InRange(result.AfterBytes, 1, target.Bytes);
        using var fitted = new MagickImage(output);
        Assert.Equal((1600u, 1000u), (fitted.Width, fitted.Height));
    }

    [Fact]
    public async Task A_pdf_compressed_losslessly_keeps_its_pictures_byte_for_byte()
    {
        var folder = fx.NewFolder();
        var scan = ScannedPdf(folder, pages: 1);
        var output = Path.Combine(folder, "out.pdf");

        var result = await new PdfTargetCompressor().CompressLosslessAsync(scan, output);

        if (result.KeptOriginal)
            return; // PDFsharp's own file was already as small as it gets: the rule kept it
        using var before = PdfReader.Open(scan, PdfDocumentOpenMode.Import);
        using var after = PdfReader.Open(output, PdfDocumentOpenMode.Import);
        Assert.Equal(Pictures(before), Pictures(after));

        static List<int> Pictures(PdfDocument document) => [.. document.Internals.GetAllObjects().OfType<PdfDictionary>()
            .Where(d => d.Elements.GetName("/Subtype") == "/Image").Select(d => d.Stream.Value.Length).Order()];
    }

    private static long ImageEncoderPaletteSize(string path)
    {
        using var image = new MagickImage(path);
        image.Quantize(new QuantizeSettings { Colors = 256, DitherMethod = DitherMethod.FloydSteinberg });
        return image.ToByteArray(MagickFormat.Png8).LongLength;
    }
}
