// Squeezy's tests check Squeezy's donut layout and gestures; Squeezy's own layout is tested through
// BuiltInData.CreateSqueezyProfiles (SqueezyLayoutTests in Squeezy.Core.Tests).

using System.Runtime.CompilerServices;

namespace Squeezy.App.Tests;

internal static class SqueezyLayoutForTests
{
    [ModuleInitializer]
    internal static void UseSqueezyLayout()
    {
        Squeezy.Core.Presets.BuiltInData.ClassicLayout = true;
        // Squeezy's copy of its Windows releases, which Squeezy doesn't use (UpdateService.MirrorRoot).
        Squeezy.App.Services.UpdateService.MirrorRoot = "https://dl.filee.sh/";
    }
}
