using Avalonia.Controls;
using Avalonia.Input;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Views;

/// <summary>Concept → video page.</summary>
public sealed partial class VideoView : ViewBase
{
    /// <summary>Creates.</summary>
    public VideoView() => InitializeComponent();

    private void OnBackdropPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is VideoViewModel page)
        {
            page.Bar.ModelsOpen = false;
            e.Handled = true;
        }
    }
}
