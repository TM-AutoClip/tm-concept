using Avalonia.Controls;

namespace TMConcept.Desktop.Views;

/// <summary>
/// The base of every window of the app (code layout 4, 0.1.87): Avalonia's <see cref="Window"/> bound to <see cref="IWindowView"/>.
/// The XAML root stays <c>Window</c>; the code-behind class derives from this one.
/// </summary>
public abstract class WindowBase : Window, IWindowView
{
}
