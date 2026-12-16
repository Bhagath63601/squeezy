// Names Setup shares with the app and Windows. Changing one breaks updates.
// Squeezy has names of its own (app id, folders, shortcuts), so its Setup never finds, updates or removes an installed
// Squeezy, and Squeezy's never touches Squeezy.

namespace Squeezy.Setup.Installation;

public static class SetupNames
{
    /// <summary>
    /// Inno Setup's AppId of Squeezy (installer/Squeezy.iss, 1.x). Apps &amp; Features lists Squeezy under the uninstall key
    /// "{id}_is1"; Setup keeps that key, so an update from 1.x leaves one entry.
    /// </summary>
    public const string AppGuid = "852EC44E-F6EB-43AB-B920-2388FCCB1437";

    public const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\{" + AppGuid + "}_is1";

    /// <summary>Squeezy 1.1 and earlier: Velopack installed it per user and registered it here (HKCU).</summary>
    public const string VelopackUninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Squeezy";

    public const string MachineEnvironmentKey = @"SYSTEM\CurrentControlSet\Control\Session Manager\Environment";
    public const string UserEnvironmentKey = "Environment";

    /// <summary>Squeezy's startup entry is the value <see cref="AppName"/> here (HKCU; WindowsPlatformServices writes it).</summary>
    public const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public const string AppName = "Squeezy";
    public const string Publisher = "Squeezy contributors";
    public const string AppExe = "Squeezy.exe";

    /// <summary>The program file of Squeezy 0.1.0, which was still named after the project Squeezy started from.</summary>
    public const string LegacyAppExe = "Filee.exe";

    /// <summary>The uninstaller next to Squeezy.exe (UpdateService.IsInstalled looks for it).</summary>
    public const string UninstallerExe = "uninstall.exe";

    /// <summary>The list of installed files next to Squeezy.exe: what the uninstaller removes and an update replaces.</summary>
    public const string InstallRecordFile = "uninstall.json";

    /// <summary>The "squeezy" command (cli\squeezy.cmd), the folder Setup puts on PATH.</summary>
    public const string CliFolder = "cli";

    /// <summary>Inno Setup's uninstaller files, removed when Setup takes over a 1.x installation.</summary>
    public static readonly IReadOnlyList<string> InnoUninstallerFiles = ["unins000.exe", "unins000.dat", "unins000.msg"];

    /// <summary>Start menu and desktop shortcut name.</summary>
    public const string ShortcutName = "Squeezy.lnk";

    /// <summary>Registry values Setup adds to the uninstall key (Inno Setup kept the same in "Inno Setup: …").</summary>
    public const string TasksValue = "Squeezy Setup: Tasks";
    public const string LanguageValue = "Squeezy Setup: Language";
    public const string ScopeValue = "Squeezy Setup: Scope";
    public const string InnoTasksValue = "Inno Setup: Selected Tasks";
    public const string InnoAppPathValue = "Inno Setup: App Path";
    public const string InnoVersionValue = "Inno Setup: Setup Version";
    public const string InnoLanguageValue = "Inno Setup: Language";

    /// <summary>Windows 10 1809: the oldest Windows Squeezy runs on (Inno Setup's MinVersion).</summary>
    public const int MinimumBuild = 17763;

    /// <summary>Where Microsoft offers the Visual C++ Redistributable (x64).</summary>
    public const string VcRedistUrl = "https://aka.ms/vs/17/release/vc_redist.x64.exe";
}
