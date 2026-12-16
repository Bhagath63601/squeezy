// Filee's tests check Filee's donut layout and gestures; Squeezy's own layout is tested through
// BuiltInData.CreateSqueezyProfiles (SqueezyLayoutTests in Filee.Core.Tests).

using System.Runtime.CompilerServices;

namespace Filee.Engines.Tests;

internal static class FileeLayoutForTests
{
    [ModuleInitializer]
    internal static void UseFileeLayout()
    {
        Filee.Core.Presets.BuiltInData.FileeLayout = true;
        Filee.Engines.Infrastructure.EngineDownloads.MirrorRoot = "https://dl.filee.sh/engines/";
    }
}
