// The Meta key goes by each system's own name: Win on Windows, Super on Linux, ⌘ on macOS (#2126).

using Squeezy.App.Services;
using Squeezy.Core.Settings;

namespace Squeezy.App.Tests;

public class GestureTextTests
{
    [Fact]
    public void The_meta_key_has_the_name_of_this_system()
    {
        var expected = OperatingSystem.IsMacOS() ? "⌘" : OperatingSystem.IsLinux() ? "Super" : "Win";

        Assert.Equal(expected, GestureText.Modifiers(ModifierKeys.Meta));
    }
}
