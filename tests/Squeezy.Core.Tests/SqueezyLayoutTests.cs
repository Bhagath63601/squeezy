// Squeezy's donuts: the compressor on the front (Ctrl + drag), Squeezy's converters on the back (Ctrl + Shift + drag).

using Squeezy.Core.Presets;
using Squeezy.Core.Profiles;
using Squeezy.Core.Settings;

namespace Squeezy.Core.Tests;

public sealed class SqueezyLayoutTests
{
    private static readonly List<ToolbarProfile> Squeezy = BuiltInData.CreateSqueezyProfiles();
    private static readonly List<ToolbarProfile> Classic = BuiltInData.CreateClassicProfiles();

    private static ToolbarProfile Donut(string id) => Squeezy.Single(p => p.Id == id);

    [Fact]
    public void Images_and_pdfs_open_on_compress_to_size_then_lossless_then_their_quality_compressor()
    {
        Assert.Equal([AskedTargetSize.PresetId, BuiltInData.LosslessPresetId, "compress-image"], Donut("images").PresetIds.Take(3));
        Assert.Equal([AskedTargetSize.PresetId, BuiltInData.LosslessPresetId, "compress-pdf"], Donut("pdf").PresetIds.Take(3));
        Assert.Equal("compress-video", Donut("video").PresetIds[0]);
        Assert.Equal("compress-audio", Donut("audio").PresetIds[0]);
    }

    [Fact]
    public void Every_donut_can_at_least_zip_and_holds_only_built_in_presets()
    {
        var ids = BuiltInData.CreatePresets().Select(p => p.Id).ToHashSet();
        foreach (var donut in Squeezy)
        {
            Assert.NotEmpty(donut.PresetIds);
            Assert.True(donut.PresetIds.Contains("zip-all") || donut.Id == "archives", donut.Id);
            Assert.All(donut.PresetIds.Concat(donut.BackPresetIds!), id => Assert.Contains(id, ids));
        }
    }

    [Fact]
    public void The_converter_donut_is_squeezys_layout_without_the_compressor_slices()
    {
        foreach (var donut in Squeezy)
        {
            var classic = Classic.Single(p => p.Id == donut.Id);
            var expected = classic.PresetIds.Concat(classic.BackPresetIds!).Distinct()
                .Where(id => !donut.PresetIds.Contains(id)).Take(ToolbarProfile.MaxSlices);
            Assert.Equal(expected, donut.BackPresetIds!);
            Assert.True(donut.BackPresetIds!.Count <= ToolbarProfile.MaxSlices, donut.Id);
        }
        Assert.Equal(["to-png", "to-jpg", "to-docx", "to-xlsx"], Donut("pdf").BackPresetIds!.Take(4));
    }

    [Fact]
    public void Shift_and_the_drag_opens_the_converter_donut()
    {
        var gestures = TriggerGesture.Defaults(converterDonut: true);
        var drags = gestures.Where(g => g.Kind == TriggerKind.Drag).ToList();
        Assert.Equal(2, drags.Count);
        Assert.Equal(DonutFace.Front, drags[0].Face);
        Assert.Equal(DonutFace.Back, drags[1].Face);
        Assert.Equal(drags[0].Modifiers | ModifierKeys.Shift, drags[1].Modifiers);
        Assert.Equal(gestures.Count - 1, TriggerGesture.Defaults(converterDonut: false).Count);
    }

    [Fact]
    public void An_existing_library_gets_lossless_after_compress_to_size_on_no_donut()
    {
        var presets = BuiltInData.CreatePresets().Where(p => p.Id != BuiltInData.LosslessPresetId).ToList();
        var profiles = BuiltInData.CreateClassicProfiles();
        var before = profiles.Select(p => string.Join(",", p.PresetIds)).ToList();

        Assert.True(SettingsMigrations.ApplyToLibrary(122, presets, profiles));

        var at = presets.FindIndex(p => p.Id == AskedTargetSize.PresetId);
        Assert.Equal(BuiltInData.LosslessPresetId, presets[at + 1].Id);
        Assert.True(presets[at + 1].Image.Lossless && presets[at + 1].Pdf.Lossless);
        Assert.Equal(before, profiles.Select(p => string.Join(",", p.PresetIds)));
        Assert.False(SettingsMigrations.ApplyToLibrary(122, presets, profiles));
    }
}
