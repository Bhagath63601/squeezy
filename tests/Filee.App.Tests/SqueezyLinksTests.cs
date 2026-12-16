// Squeezy doesn't send people to Filee's author: no sponsor buttons, no preset gallery, no Filee download server, its
// own website link.

using System.Xml.Linq;
using Filee.App.Services;

namespace Filee.App.Tests;

public sealed class SqueezyLinksTests
{
    private static string Source(string relative) =>
        Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Filee.App", relative);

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
        Assert.Equal(UpdateService.RepositoryUrl, UpdateService.WebsiteUrl);
        // Filee's tests point MirrorRoot at Filee's server as they start (FileeLayoutForTests); Squeezy starts with none.
        Assert.Contains("internal static string MirrorRoot { get; set; } = \"\";",
            File.ReadAllText(Source("Services/UpdateService.cs")));
    }
}
