// "4.3 MB → 49 KB · 99% smaller": what a finished job made of its files' sizes, in its toast and on its Home card.

using Squeezy.Core.Localization;
using Squeezy.Core.Presets;

namespace Squeezy.App.Services;

public static class ResultSizes
{
    /// <summary>The before → after line, or null when the sizes aren't known.</summary>
    public static string? Text(ILocalizer loc, long before, long after)
    {
        if (before <= 0 || after <= 0)
            return null;
        string from = AskedCompression.SizeText(before), to = AskedCompression.SizeText(after);
        if (after < before && AskedCompression.PercentSmaller(before, after) is var smaller and > 0)
            return loc.Format("result.sizes_smaller", from, to, smaller);
        if (after > before && (int)Math.Round((after - before) * 100.0 / before) is var larger and > 0)
            return loc.Format("result.sizes_larger", from, to, larger);
        return loc.Format("result.sizes_same", from, to);
    }
}
