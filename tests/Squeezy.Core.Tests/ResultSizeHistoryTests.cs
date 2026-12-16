// The before and after sizes a finished job saves with its history entry (Squeezy's results line).

using Squeezy.Core.Conversion;
using Squeezy.Core.History;
using Squeezy.Core.Presets;

namespace Squeezy.Core.Tests;

public sealed class ResultSizeHistoryTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("squeezy-sizes-").FullName;

    public void Dispose() => Directory.Delete(_folder, true);

    private string Write(string name, int bytes)
    {
        var path = Path.Combine(_folder, name);
        File.WriteAllBytes(path, new byte[bytes]);
        return path;
    }

    private static ConversionJob Job(params string[] sources) =>
        new(sources, BuiltInData.CreatePresets().Single(p => p.Id == AskedTargetSize.PresetId), "Compress to size");

    [Fact]
    public void Sizes_add_up_the_files_that_got_a_new_result_and_skip_one_kept_as_it_was()
    {
        string a = Write("a.jpg", 1000), b = Write("b.png", 3000), kept = Write("kept.jpg", 500);
        var job = Job(a, b, kept);
        foreach (var file in job.Files)
            file.State = FileState.Done;
        job.Files[0].Outputs.Add(Write("a-small.jpg", 100));
        job.Files[1].Outputs.Add(Write("b-small.png", 200));
        var entry = HistoryEntry.From(job);
        Assert.Equal(4000, entry.SourceBytes);
        Assert.Equal(300, entry.OutputBytes);
    }

    [Fact]
    public void A_replaced_original_or_a_failed_job_has_no_sizes()
    {
        var a = Write("a.jpg", 1000);
        var job = Job(a);
        var file = Assert.Single(job.Files);
        file.State = FileState.Done;
        file.Outputs.Add(a); // written over its original
        Assert.Equal((0L, 0L), (HistoryEntry.From(job).SourceBytes, HistoryEntry.From(job).OutputBytes));

        var failed = Job(Write("b.jpg", 1000));
        failed.Files[0].State = FileState.Failed;
        Assert.Equal(0, HistoryEntry.From(failed).SourceBytes);
    }
}
