// "Compress to size": the real window opened from the donut, the size it starts at, a typed size, the files already
// under it, the compression it starts (or Esc starting nothing), and the size kept for the next drop.

using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Squeezy.App.Services;
using Squeezy.App.ViewModels;
using Squeezy.App.Views;
using Squeezy.Core.Compression;
using Squeezy.Core.Conversion;
using Squeezy.Core.Localization;
using Squeezy.Core.Presets;
using Squeezy.Core.Settings;
using ImageMagick;

namespace Squeezy.App.Tests;

[Collection("MainWindow")]
public class AskTargetSizeTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string Photo(string folder, string name, uint width = 3000, uint height = 2000)
    {
        using var image = new MagickImage("plasma:skyblue-olive", width, height);
        image.AddNoise(NoiseType.Gaussian, 0.3);
        image.Quality = 95;
        var path = Path.Combine(folder, name);
        image.Write(path, MagickFormat.Jpeg);
        return path;
    }

    private static async Task<AskTargetSizeWindow> WaitForWindow(WindowService windows)
    {
        for (var i = 0; i < 300; i++)
        {
            Dispatcher.UIThread.RunJobs();
            if (windows.AskTargetSize is { IsVisible: true } open)
            {
                RenderTests.Pump();
                return open;
            }
            await Task.Delay(10, Ct);
        }
        throw new TimeoutException("The target size window didn't open");
    }

    private static async Task<JobViewModel> WaitForJob(ConversionService conversions, HashSet<string> before)
    {
        for (var i = 0; i < 1000; i++)
        {
            Dispatcher.UIThread.RunJobs();
            if (conversions.Jobs.FirstOrDefault(j => !before.Contains(j.Job.Id)) is { Job.State: JobState.Completed or JobState.Failed } job)
                return job;
            await Task.Delay(20, Ct);
        }
        throw new TimeoutException("The compression didn't finish");
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Dropping_a_photo_asks_for_a_size_then_fits_it_under_or_esc_starts_nothing(bool cancel)
    {
        TestServices.EnsureInitialized();
        var folder = Directory.CreateTempSubdirectory("squeezy-ask-target-").FullName;
        var store = AppHost.Get<UserDataStore>();
        var profile = store.Profiles.Single(p => p.Id == "images");
        var previous = profile.PresetIds;
        var preset = store.FindPreset(AskedTargetSize.PresetId)!;
        var (previousOutput, previousImage, previousPdf) = (preset.Output, preset.Image.Clone(), preset.Pdf.Clone());
        var conversions = AppHost.Get<ConversionService>();
        var before = conversions.Jobs.Select(j => j.Job.Id).ToHashSet();
        var radial = AppHost.Get<RadialController>();
        var windows = AppHost.Get<WindowService>();
        try
        {
            Assert.True(preset.AskTargetSize);
            var photo = Photo(folder, "exam-photo.jpg");
            profile.PresetIds = [AskedTargetSize.PresetId];
            preset.Output = new() { Location = OutputLocation.CustomFolder, CustomFolder = folder, FileNamePattern = "{name}-small", OnlyIfSmaller = true };
            radial.ShowForFiles(450, 400, [photo]);
            var donut = radial.Window!.DonutControl;
            Assert.True(donut.HandleKey(Key.Right));
            Assert.True(donut.HandleKey(Key.Enter));

            var dialog = await WaitForWindow(windows);
            var vm = Assert.IsType<AskTargetSizeViewModel>(dialog.DataContext);
            Assert.False(radial.IsVisible);
            Assert.DoesNotContain(conversions.Jobs, j => !before.Contains(j.Job.Id));
            Assert.Equal("Compress to size", dialog.StartCompression.Content);
            Assert.Equal("exam-photo.jpg", vm.FilesText);
            // A new library starts at the exam-photo limit, picked as a button.
            Assert.Equal(new TargetSize(50_000), vm.Target);
            Assert.Equal("50 KB", vm.Selected?.Label);

            // A typed size takes over from the button; one that isn't a size can't start.
            vm.CustomText = "tiny";
            Assert.False(vm.IsValid);
            Assert.False(dialog.StartCompression.IsEnabled);
            Assert.NotNull(vm.Error);
            vm.CustomText = "60 kb";
            Assert.Null(vm.Selected);
            Assert.Equal(new TargetSize(60_000), vm.Target);
            Assert.Null(vm.AlreadyUnderText);
            vm.CustomText = "25 MB";
            Assert.Equal("1 of these files are already under 25 MB: they stay as they are.", vm.AlreadyUnderText);
            vm.Selected = vm.Choices.Single(c => c.Size.Bytes == 50_000);
            Assert.Equal("", vm.CustomText);
            RenderTests.Pump();
            if (Environment.GetEnvironmentVariable("SQUEEZY_SCREENSHOTS") is { Length: > 0 } shots)
            {
                using var frame = dialog.CaptureRenderedFrame()!;
                frame.Save(Path.Combine(shots, "ask-target-size.png"));
            }

            dialog.KeyPress(cancel ? Key.Escape : Key.Enter, RawInputModifiers.None, PhysicalKey.None, null);
            RenderTests.Pump();
            Assert.False(dialog.IsVisible);

            if (cancel)
            {
                await Task.Delay(50, Ct);
                Dispatcher.UIThread.RunJobs();
                Assert.DoesNotContain(conversions.Jobs, j => !before.Contains(j.Job.Id));
                Assert.Equal([photo], Directory.EnumerateFiles(folder));
                return;
            }

            var job = await WaitForJob(conversions, before);
            Assert.True(job.Job.State == JobState.Completed, string.Join("; ", job.Job.Files.Select(f => $"{f.ErrorKey} {f.ErrorDetail}")));
            var output = Assert.Single(job.Job.Outputs);
            Assert.Equal("exam-photo-small.jpg", Path.GetFileName(output));
            Assert.InRange(new FileInfo(output).Length, 1, 50_000);
            // The saved preset still asks, and starts from the size chosen.
            Assert.True(preset.AskTargetSize);
            Assert.Equal(new TargetSize(50_000), AskedTargetSize.LastOf(preset));
        }
        finally
        {
            windows.AskTargetSize?.Close();
            radial.Close(animate: false);
            profile.PresetIds = previous;
            preset.Output = previousOutput;
            preset.Image = previousImage;
            preset.Pdf = previousPdf;
            store.SaveLibrary();
            Directory.Delete(folder, true);
        }
    }

    [AvaloniaFact]
    public void A_size_chosen_last_time_that_isnt_a_button_starts_typed()
    {
        TestServices.EnsureInitialized();
        var vm = new AskTargetSizeViewModel(["a.jpg"], new TargetSize(30_000), AppHost.Get<ILocalizer>());

        Assert.Null(vm.Selected);
        Assert.Equal("30 KB", vm.CustomText);
        Assert.Equal(new TargetSize(30_000), vm.Target);
    }

    [AvaloniaFact]
    public void Other_files_dropped_with_pictures_dont_count_toward_the_size()
    {
        var preset = BuiltInData.CreatePresets().Single(p => p.Id == AskedTargetSize.PresetId);

        Assert.True(AskedTargetSize.Asks(preset));
        Assert.False(AskedTargetSize.Applies(preset, "notes.docx"));
        Assert.True(AskedTargetSize.Applies(preset, "scan.pdf"));
    }
}
