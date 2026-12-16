// "Compress to size": reading typed sizes, the binary search for the best quality, and the preset a drop runs with.

using Squeezy.Core.Compression;
using Squeezy.Core.Presets;

namespace Squeezy.Core.Tests;

public class TargetSizeTests
{
    [Theory]
    [InlineData("50KB", 50_000)]
    [InlineData("50 kb", 50_000)]
    [InlineData("  20k ", 20_000)]
    [InlineData("1.5 MB", 1_500_000)]
    [InlineData("1,5mb", 1_500_000)]
    [InlineData("2m", 2_000_000)]
    [InlineData("25 MB", 25_000_000)]
    [InlineData("300000", 300_000)]
    [InlineData("1 GB", 1_000_000_000)]
    public void Sizes_read_as_people_type_them(string text, long bytes) =>
        Assert.Equal(new TargetSize(bytes), TargetSize.Parse(text));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("small")]
    [InlineData("-5 KB")]
    [InlineData("0 KB")]
    [InlineData("4 KB")] // under the smallest target a picture stays readable at
    [InlineData("3 GB")]
    [InlineData("50 KBB")]
    [InlineData("5 TB")]
    public void Anything_else_is_not_a_size(string? text) => Assert.Null(TargetSize.Parse(text));

    [Theory]
    [InlineData(50_000, "50 KB")]
    [InlineData(20_000, "20 KB")]
    [InlineData(1_000_000, "1 MB")]
    [InlineData(1_500_000, "1.5 MB")]
    [InlineData(25_000_000, "25 MB")]
    public void Sizes_are_written_without_needless_decimals(long bytes, string text) =>
        Assert.Equal(text, new TargetSize(bytes).ToString());

    [Fact]
    public void The_common_targets_run_smallest_first_and_include_the_exam_photo_limit()
    {
        Assert.Equal(TargetSize.Common.OrderBy(t => t.Bytes), TargetSize.Common);
        Assert.Contains(TargetSize.Default, TargetSize.Common);
        Assert.Equal(50_000, TargetSize.Default.Bytes);
    }

    [Fact]
    public void Megabytes_round_trip_to_the_byte() =>
        Assert.All(TargetSize.Common, t => Assert.Equal(t, TargetSize.FromMegabytes(t.Megabytes)));

    [Theory]
    [InlineData(5_000)]
    [InlineData(41_000)]
    [InlineData(97_000)]
    [InlineData(1_000_000)]
    public void The_search_finds_the_highest_quality_that_fits_in_few_tries(long limit)
    {
        // Size grows with quality, as an encoder's does: 1 KB per quality point.
        static long Size(int quality) => quality * 1_000L;
        var found = QualitySearch.Highest(30, 92, limit, quality => quality, Size, out var attempts);

        var expected = Enumerable.Range(30, 63).Where(q => Size(q) <= limit).DefaultIfEmpty(-1).Max();
        Assert.Equal(expected, found?.Quality ?? -1);
        Assert.InRange(attempts, 1, 7); // 63 qualities, halved each try
    }

    [Fact]
    public void The_search_never_returns_a_result_over_the_limit_even_when_size_wobbles()
    {
        // Some encoders are a few bytes bigger at a lower quality: whatever is returned still fits.
        long Wobbly(int q) => q * 1_000L + (q % 3 == 0 ? 2_500 : 0);
        for (long limit = 30_000; limit <= 95_000; limit += 777)
        {
            if (QualitySearch.Highest(30, 92, limit, q => q, Wobbly, out _) is { } found)
                Assert.True(Wobbly(found.Quality) <= limit);
        }
    }

    [Theory]
    [InlineData(4_000_000, 50_000, 0.5)] // far over: halve the sides at once
    [InlineData(60_000, 50_000, 0.87)] // just over: aim a little under
    [InlineData(51_000, 50_000, 0.9)] // barely over: still take 10% off
    public void Shrinking_aims_at_the_limit_within_bounds(long size, long limit, double scale) =>
        Assert.Equal(scale, QualitySearch.NextScale(size, limit), 2);

    [Fact]
    public void The_built_in_preset_asks_for_a_size_and_never_overwrites()
    {
        var preset = BuiltInData.CreatePresets().Single(p => p.Id == AskedTargetSize.PresetId);

        Assert.True(AskedTargetSize.Asks(preset));
        Assert.Equal(BuiltInData.SameAsSource, preset.TargetFormat);
        Assert.Equal("{name}-small", preset.Output.FileNamePattern);
        Assert.True(preset.Output.OnlyIfSmaller); // never worse
        Assert.False(preset.Image.KeepMetadata);
    }

    [Fact]
    public void The_preset_is_first_on_the_images_and_pdf_donuts()
    {
        var profiles = BuiltInData.CreateProfiles();
        Assert.Equal(AskedTargetSize.PresetId, profiles.Single(p => p.Id == "images").PresetIds[0]);
        Assert.Equal(AskedTargetSize.PresetId, profiles.Single(p => p.Id == "pdf").PresetIds[0]);
    }

    [Fact]
    public void A_drop_runs_with_the_target_for_pictures_and_pdfs_and_asks_no_more()
    {
        var preset = BuiltInData.CreatePresets().Single(p => p.Id == AskedTargetSize.PresetId);

        var run = AskedTargetSize.Apply(preset, new TargetSize(2_000_000));

        Assert.Equal(2.0, run.Image.MaxSizeMb);
        Assert.Equal(2.0, run.Pdf.MaxSizeMb);
        Assert.False(run.AskTargetSize);
        Assert.False(AskedTargetSize.Asks(run));
        Assert.Equal(new TargetSize(2_000_000), AskedTargetSize.LastOf(run));
        Assert.True(preset.AskTargetSize); // the saved preset is left alone
    }

    [Theory]
    [InlineData("photo.jpg", true)]
    [InlineData("shot.PNG", true)]
    [InlineData("pic.webp", true)]
    [InlineData("scan.pdf", true)]
    [InlineData("notes.docx", false)]
    [InlineData("clip.mp4", false)]
    public void The_target_applies_to_pictures_and_pdfs(string file, bool applies)
    {
        var preset = BuiltInData.CreatePresets().Single(p => p.Id == AskedTargetSize.PresetId);
        Assert.Equal(applies, AskedTargetSize.Applies(preset, file));
    }

    [Fact]
    public void A_pdf_limit_counts_for_pdf_results_only()
    {
        var preset = AskedTargetSize.Apply(BuiltInData.CreatePresets().Single(p => p.Id == AskedTargetSize.PresetId), new TargetSize(50_000));

        Assert.Equal(50_000, SizeLimit.For(preset, "out.pdf"));
        Assert.Equal(50_000, SizeLimit.For(preset, "out.jpg"));
        Assert.Equal(0, SizeLimit.For(preset, "out.docx"));
        Assert.Equal("61.2 KB > 50 KB", SizeLimit.Describe(61_200, 50_000, image: true));
    }

    [Fact]
    public void Only_a_smaller_result_replaces_nothing_and_counts_as_saved()
    {
        var folder = Directory.CreateTempSubdirectory("squeezy-settle").FullName;
        try
        {
            var source = Path.Combine(folder, "a.bin");
            File.WriteAllBytes(source, new byte[1000]);
            var bigger = Path.Combine(folder, "bigger.part");
            File.WriteAllBytes(bigger, new byte[1200]);
            var kept = CompressionResult.Settle(source, bigger, Path.Combine(folder, "a-small.bin"));
            Assert.True(kept.KeptOriginal);
            Assert.False(File.Exists(bigger));
            Assert.Equal(0, kept.PercentSaved);

            var smaller = Path.Combine(folder, "smaller.part");
            File.WriteAllBytes(smaller, new byte[250]);
            var saved = CompressionResult.Settle(source, smaller, Path.Combine(folder, "a-small.bin"));
            Assert.False(saved.KeptOriginal);
            Assert.Equal(75, saved.PercentSaved);
            Assert.True(File.Exists(Path.Combine(folder, "a-small.bin")));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
