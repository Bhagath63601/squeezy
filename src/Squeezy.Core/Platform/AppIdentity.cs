// The name this build runs under. Squeezy is built from Squeezy's source; giving it its own name for its settings,
// work and engine folders, single-instance lock and Windows registrations lets it run next to an installed Squeezy
// without sharing settings with it or handing it files.

namespace Squeezy.Core.Platform;

/// <summary>The app's name for folders, locks, registry entries and window titles.</summary>
public static class AppIdentity
{
    /// <summary>"Squeezy": shown to people and used for Windows and macOS folders and entries.</summary>
    public const string Name = "Squeezy";

    /// <summary>"squeezy": for Linux folders and file name prefixes.</summary>
    public const string LowerName = "squeezy";
}
