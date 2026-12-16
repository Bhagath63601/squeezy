using System.Reflection;

namespace Squeezy.Setup;

/// <summary>Facts about this Setup program.</summary>
public static class SetupInfo
{
    /// <summary>GitHub repository from Directory.Build.props (SqueezyRepositoryUrl).</summary>
    public static string RepositoryUrl =>
        typeof(SetupInfo).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(a => a.Key == "RepositoryUrl")?.Value ?? "https://github.com/Bhagath63601/squeezy";

    /// <summary>Where Squeezy is downloaded: its releases page (Squeezy's was filee.sh).</summary>
    public static string WebsiteUrl => RepositoryUrl.TrimEnd('/') + "/releases";

    /// <summary>The version this Setup program was built as (the payload says which Squeezy it installs).</summary>
    public static string Version =>
        typeof(SetupInfo).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0.0.0";
}
