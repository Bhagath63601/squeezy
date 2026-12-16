using Avalonia.Controls;
using Avalonia.Interactivity;
using Squeezy.App.Services;
using Squeezy.App.ViewModels;
using Squeezy.Core.Compression;

namespace Squeezy.App.Views;

public partial class AskTargetSizeWindow : Window
{
    public AskTargetSizeWindow()
    {
        InitializeComponent();
        Motion.Track(this);
        UiZoom.Track(this);
        // Ready for the arrow keys on the sizes, or for typing when the last size was a custom one.
        Opened += (_, _) =>
        {
            if (DataContext is AskTargetSizeViewModel { Selected: null })
            {
                CustomBox.Focus();
                CustomBox.SelectAll();
            }
            else
            {
                Sizes.Focus();
            }
        };
    }

    /// <summary>The size chosen, or null when the window was cancelled or closed.</summary>
    public TargetSize? Result { get; private set; }

    private void OnStart(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not AskTargetSizeViewModel { Target: { } target })
            return;
        Result = target;
        Close();
    }

    private void OnCancel(object? sender, RoutedEventArgs e) => Close();
}
