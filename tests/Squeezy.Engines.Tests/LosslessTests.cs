// Squeezy's "Lossless": JPEG, PNG and PDF made smaller with nothing in them changed, through the job queue with the
// built-in preset as a drop does. jpegtran, oxipng and qpdf are the system's copies here (Ubuntu: libjpeg-turbo-progs,
// qpdf; oxipng from its release); a test that needs one it can't find is skipped.

using Squeezy.Core.Conversion;
using Squeezy.Core.Presets;
using Squeezy.Engines.Compression;
using ImageMagick;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace Squeezy.Engines.Tests;

public class LosslessTests(EngineFixture fx) : IClassFixture<EngineFixture>
{
    private static Preset Lossless() => BuiltInData.CreatePresets().Single(p => p.Id == BuiltInData.LosslessPresetId);

    private static string Done(ConversionJob job)
    {
        Assert.True(job.State == JobState.Completed, string.Join("; ", job.Files.Select(f => $"{f.ErrorKey} {f.ErrorDetail}")));
        return Assert.Single(job.Outputs);
    }

    private static void SamePixels(string expected, string actual)
    {
        using var a = new MagickImage(expected);
        using var b = new MagickImage(actual);
        Assert.Equal((a.Width, a.Height), (b.Width, b.Height));
        Assert.Equal(0, a.Compare(b, ErrorMetric.Absolute));
    }

    [Fact]
    public async Task A_jpeg_gets_smaller_with_the_same_pixels_and_its_exif()
    {
        Assert.SkipUnless(LosslessTools.Locate(LosslessTools.Jpegtran) is not null, "jpegtran not found");
        var folder = fx.NewFolder();
        var photo = Path.Combine(folder, "photo.jpg");
        using (var image = new MagickImage("plasma:skyblue-olive", 1200, 900))
        {
            var exif = new ExifProfile();
            exif.SetValue(ExifTag.Model, "Camera 12");
            image.SetProfile(exif);
            image.Quality = 92;
            image.Settings.SetDefine(MagickFormat.Jpeg, "optimize-coding", "false");
            image.Write(photo, MagickFormat.Jpeg);
        }

        var output = Done(await fx.ConvertAsync([photo], Lossless()));

        Assert.Equal("photo-small.jpg", Path.GetFileName(output));
        Assert.True(new FileInfo(output).Length < new FileInfo(photo).Length);
        SamePixels(photo, output);
        using var result = new MagickImage(output);
        Assert.Equal("Camera 12", result.GetExifProfile()?.GetValue(ExifTag.Model)?.Value);
    }

    [Fact]
    public async Task A_png_gets_smaller_with_the_same_pixels()
    {
        var folder = fx.NewFolder();
        var picture = Path.Combine(folder, "screen.png");
        using (var image = new MagickImage("gradient:white-navy", 800, 600))
        {
            image.Settings.SetDefine(MagickFormat.Png, "compression-level", "1");
            image.Write(picture, MagickFormat.Png);
        }

        var output = Done(await fx.ConvertAsync([picture], Lossless()));

        Assert.True(new FileInfo(output).Length < new FileInfo(picture).Length);
        SamePixels(picture, output);
    }

    [Fact]
    public void Without_oxipng_imagemagick_packs_the_same_pixels()
    {
        var folder = fx.NewFolder();
        var picture = Path.Combine(folder, "screen.png");
        using (var image = new MagickImage("gradient:white-navy", 400, 300))
        {
            image.Settings.SetDefine(MagickFormat.Png, "compression-level", "1");
            image.Write(picture, MagickFormat.Png);
        }
        var output = Path.Combine(folder, "out.png");

        LosslessTools.MagickPng(picture, output);

        Assert.True(new FileInfo(output).Length < new FileInfo(picture).Length);
        SamePixels(picture, output);
    }

    [Fact]
    public async Task A_pdf_gets_smaller_with_its_pages_and_metadata()
    {
        var folder = fx.NewFolder();
        var path = Path.Combine(folder, "report.pdf");
        using (var document = new PdfDocument())
        {
            document.Options.CompressContentStreams = false;
            document.Info.Title = "Quarterly report";
            for (var i = 0; i < 20; i++)
            {
                var page = document.AddPage();
                using var gfx = XGraphics.FromPdfPage(page);
                for (var line = 0; line < 60; line++)
                    gfx.DrawLine(XPens.Black, 40, 40 + line * 12, 40 + (line * 37 + i * 11) % 500, 40 + line * 12);
            }
            document.Save(path);
        }

        var output = Done(await fx.ConvertAsync([path], Lossless()));

        Assert.Equal("report-small.pdf", Path.GetFileName(output));
        Assert.True(new FileInfo(output).Length < new FileInfo(path).Length);
        using var result = PdfReader.Open(output, PdfDocumentOpenMode.Import);
        Assert.Equal(20, result.PageCount);
        Assert.Equal("Quarterly report", result.Info.Title);
    }

    [Fact]
    public async Task A_file_already_packed_tight_comes_out_as_the_original()
    {
        Assert.SkipUnless(LosslessTools.Locate(LosslessTools.Oxipng) is not null, "oxipng not found");
        var folder = fx.NewFolder();
        var picture = Path.Combine(folder, "tiny.png");
        using (var image = new MagickImage("xc:white", 4, 4))
            image.Write(picture, MagickFormat.Png);
        var once = Done(await fx.ConvertAsync([picture], Lossless()));
        File.Move(once, picture, overwrite: true);

        var output = Done(await fx.ConvertAsync([picture], Lossless()));

        // Never worse: "only if smaller" puts the original in place of a result that isn't smaller.
        Assert.Equal(File.ReadAllBytes(picture), File.ReadAllBytes(output));
    }
}
