// "Compress to size": the window a drop on the "Compress to size" preset opens. The user picks one of the common
// limits (50 KB, 2 MB, 25 MB …) or types their own, and sees how many of the dropped files are already under it.

using CommunityToolkit.Mvvm.ComponentModel;
using Squeezy.Core.Compression;
using Squeezy.Core.Localization;
using Squeezy.Core.Presets;

namespace Squeezy.App.ViewModels;

/// <summary>One of the sizes offered as a button.</summary>
public sealed record TargetSizeChoice(TargetSize Size)
{
    public string Label => Size.ToString();
}

public sealed partial class AskTargetSizeViewModel : ObservableObject
{
    private readonly ILocalizer _loc;
    private readonly IReadOnlyList<long> _sizes;

    /// <param name="files">The pictures and PDFs the size applies to.</param>
    /// <param name="start">The size chosen last time (or the default): selected, or typed when it isn't a common one.</param>
    public AskTargetSizeViewModel(IReadOnlyList<string> files, TargetSize start, ILocalizer loc)
    {
        _loc = loc;
        _sizes = [.. files.Select(f => File.Exists(f) ? new FileInfo(f).Length : 0)];
        Choices = [.. TargetSize.Common.Select(size => new TargetSizeChoice(size))];
        FilesText = files.Count == 1 ? Path.GetFileName(files[0]) : loc.Format("compression.files", files.Count);
        SizeNowText = loc.Format("compression.size_now", AskedCompression.SizeText(_sizes.Sum()));
        _selected = Choices.FirstOrDefault(choice => choice.Size == start);
        _customText = _selected is null ? start.ToString() : "";
    }

    public IReadOnlyList<TargetSizeChoice> Choices { get; }
    public string FilesText { get; }
    public string SizeNowText { get; }

    [ObservableProperty, NotifyPropertyChangedFor(nameof(Target), nameof(IsValid), nameof(AlreadyUnderText), nameof(Error))]
    private TargetSizeChoice? _selected;

    [ObservableProperty, NotifyPropertyChangedFor(nameof(Target), nameof(IsValid), nameof(AlreadyUnderText), nameof(Error))]
    private string _customText;

    // Picking a button clears what was typed; typing a size lets go of the button, so only one of them ever counts.
    partial void OnSelectedChanged(TargetSizeChoice? value)
    {
        if (value is not null)
            CustomText = "";
    }

    partial void OnCustomTextChanged(string value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            Selected = null;
    }

    /// <summary>The size chosen: what is typed when it reads as a size, else the button picked; null for neither.</summary>
    public TargetSize? Target => string.IsNullOrWhiteSpace(CustomText) ? Selected?.Size : TargetSize.Parse(CustomText);

    public bool IsValid => Target is not null;

    /// <summary>Said when typed text isn't a size the compressors take.</summary>
    public string? Error => !string.IsNullOrWhiteSpace(CustomText) && TargetSize.Parse(CustomText) is null ? _loc["target_size.invalid"] : null;

    /// <summary>"2 of these files are already under 50 KB: they stay as they are."; null when none is.</summary>
    public string? AlreadyUnderText => Target is { } target && _sizes.Count(size => size <= target.Bytes) is > 0 and var count
        ? _loc.Format("target_size.already_under", count, target.ToString())
        : null;
}
