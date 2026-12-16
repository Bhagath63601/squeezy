// Squeezy doesn't send people to Squeezy's author: no sponsor buttons, no preset gallery, no Squeezy download server, its
// own website link.

using System.Xml.Linq;
using Squeezy.App.Services;

namespace Squeezy.App.Tests;

public sealed class SqueezyLinksTests
{
    private static string Source(string relative) =>
        Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Squeezy.App", relative);

    [Theory]
    [InlineData("Views/MainWindow.axaml")]
    [InlineData("Views/Pages/AboutPage.axaml")]
    public void Every_sponsor_button_is_hidden(string layout)
    {
        var buttons = XDocument.Load(Source(layout)).Descendants()
            .Where(e => e.Name.LocalName == "Button" && (string?)e.Attribute("Click") == "OnSponsor").ToList();
        Assert.NotEmpty(buttons);
        Assert.All(buttons, b => Assert.Equal("False", (string?)b.Attribute("IsVisible")));
    }

    [Fact]
    public void The_preset_gallery_buttons_are_hidden()
    {
        var buttons = XDocument.Load(Source("Views/Pages/PresetsPage.axaml")).Descendants()
            .Where(e => e.Name.LocalName == "Button"
                        && (string?)e.Attribute(XName.Get("Name", "http://schemas.microsoft.com/winfx/2006/xaml")) is "GalleryButton" or "GalleryExportButton")
            .ToList();
        Assert.Equal(2, buttons.Count);
        Assert.All(buttons, b => Assert.Equal("False", (string?)b.Attribute("IsVisible")));
    }

    [Fact]
    public void Updates_and_the_website_lead_to_squeezys_repository()
    {
        Assert.Equal("https://github.com/Bhagath63601/squeezy", UpdateService.RepositoryUrl);
        Assert.Equal(UpdateService.RepositoryUrl + "/releases", UpdateService.WebsiteUrl);
        // Squeezy's tests point MirrorRoot at Squeezy's server as they start (SqueezyLayoutForTests); Squeezy starts with none.
        Assert.Contains("internal static string MirrorRoot { get; set; } = \"\";",
            File.ReadAllText(Source("Services/UpdateService.cs")));
    }

    /// <summary>The right-click entry opens the compressor donut, so in every language it says compress, not convert.</summary>
    [Fact]
    public void The_right_click_entry_says_compress_with_squeezy_in_every_language()
    {
        var folder = Source(Path.Combine("Assets", "i18n"));
        var labels = Directory.GetFiles(folder, "*.json").ToDictionary(Path.GetFileNameWithoutExtension, f =>
            System.Text.Json.JsonDocument.Parse(File.ReadAllText(f)).RootElement);
        Assert.Equal("Compress with Squeezy", labels["en"].GetProperty("general.context_menu_label").GetString());
        Assert.Equal("Squeezyで圧縮", labels["ja"].GetProperty("general.context_menu_label").GetString());
        foreach (var (language, texts) in labels)
        {
            var label = texts.GetProperty("general.context_menu_label").GetString()!;
            Assert.Contains("Squeezy", label);
            foreach (var key in new[] { "general.context_menu", "general.context_menu_macos", "general.context_menu_linux", "general.modern_menu_on" })
                Assert.True(texts.GetProperty(key).GetString()!.Contains(label), $"{language}: {key} doesn't name \"{label}\"");
        }
    }
}
