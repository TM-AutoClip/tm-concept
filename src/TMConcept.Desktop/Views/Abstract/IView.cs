namespace TMConcept.Desktop.Views;

/// <summary>
/// A view of the app (a page, a settings section, a part of a page; code layout 4, 0.1.87): an Avalonia control bound to a view model through
/// its data context. Every user control of the app derives from <see cref="ViewBase"/>, every window from <see cref="WindowBase"/>.
/// </summary>
public interface IView
{
    /// <summary>The view model the view shows (Avalonia's data context).</summary>
    object? DataContext { get; set; }
}
