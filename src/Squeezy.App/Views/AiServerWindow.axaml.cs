using Avalonia.Controls;
using Avalonia.Interactivity;
using Squeezy.App.Services;
using Squeezy.App.ViewModels.Pages;

namespace Squeezy.App.Views;

/// <summary>Modal AI server choice of the Engines page (its view model is the DataContext).</summary>
public partial class AiServerWindow : Window
{
    public AiServerWindow()
    {
        InitializeComponent();
        Motion.Track(this);
        UiZoom.Track(this);
        // An address typed just before closing is saved now rather than after the typing pause.
        Closed += (_, _) => (DataContext as EnginesPageViewModel)?.SaveOpenAiServerUrl();
    }

    private void OnClose(object? sender, RoutedEventArgs e) => Close();
}
