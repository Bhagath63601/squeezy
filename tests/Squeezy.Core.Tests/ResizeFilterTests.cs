// The resampling filter (#1601) is a preset option: saved by name, Automatic when missing or unknown, so a filter
// from a newer Squeezy doesn't make an older one reset the whole presets file.

using System.Text.Json;
using Squeezy.Core.Presets;
using Squeezy.Core.Settings;

namespace Squeezy.Core.Tests;

public class ResizeFilterTests
{
    [Fact]
    public void The_filter_is_saved_by_name_and_read_leniently()
    {
        var preset = new Preset { TargetFormat = "png", Image = { ResizeFilter = ResizeFilter.CatmullRom } };

        var json = JsonSerializer.Serialize(preset, SqueezyJsonContext.Default.Preset);

        Assert.Contains("\"resizeFilter\": \"CatmullRom\"", json);
        Assert.Equal(ResizeFilter.CatmullRom, JsonSerializer.Deserialize(json, SqueezyJsonContext.Default.Preset)!.Image.ResizeFilter);

        var old = JsonSerializer.Deserialize("""{"targetFormat":"png","image":{"resize":"Percent"}}""", SqueezyJsonContext.Default.Preset)!;
        var newer = JsonSerializer.Deserialize("""{"targetFormat":"png","image":{"resize":"Percent","resizeFilter":"Spline36"}}""", SqueezyJsonContext.Default.Preset)!;
        Assert.Equal((ResizeMode.Percent, ResizeFilter.Auto), (old.Image.Resize, old.Image.ResizeFilter));
        Assert.Equal((ResizeMode.Percent, ResizeFilter.Auto), (newer.Image.Resize, newer.Image.ResizeFilter));
    }
}
