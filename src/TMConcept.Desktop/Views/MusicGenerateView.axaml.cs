using Avalonia;
using Avalonia.Controls;

namespace TMConcept.Desktop.Views;

/// <summary>
/// The music model choice (S3, 28 Nov 2026, B8 of the code layout report: the list, its item look and the yellow card note were written out
/// on the "Müzik üret" page and twice on the video page): the view of <see cref="ViewModels.MusicGenerateViewModel"/>, its data context.
/// <see cref="Tip"/> is the page's own help text for the choice.
/// </summary>
public sealed partial class MusicGenerateView : UserControl
{
    /// <summary>The help text next to the list.</summary>
    public static readonly StyledProperty<string?> TipProperty = AvaloniaProperty.Register<MusicGenerateView, string?>(nameof(Tip));

    /// <summary>Creates.</summary>
    public MusicGenerateView() => InitializeComponent();

    /// <summary>The help text next to the list.</summary>
    public string? Tip
    {
        get => GetValue(TipProperty);
        set => SetValue(TipProperty, value);
    }
}
