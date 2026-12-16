// Filee's tests check Filee's donut layout and gestures; Squeezy's own layout is tested through
// BuiltInData.CreateSqueezyProfiles (SqueezyLayoutTests in Filee.Core.Tests).

using System.Runtime.CompilerServices;

namespace Filee.App.Tests;

internal static class FileeLayoutForTests
{
    [ModuleInitializer]
    internal static void UseFileeLayout()
    {
        Filee.Core.Presets.BuiltInData.FileeLayout = true;
        // Filee's copy of its Windows releases, which Squeezy doesn't use (UpdateService.MirrorRoot).
        Filee.App.Services.UpdateService.MirrorRoot = "https://dl.filee.sh/";
    }
}
