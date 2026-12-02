using Avalonia.Controls;

namespace TMConcept.Desktop.Views;

/// <summary>
/// The base of every user control of the app (code layout 4, 0.1.87): Avalonia's <see cref="UserControl"/> bound to <see cref="IView"/>.
/// The XAML root stays <c>UserControl</c>; the code-behind class derives from this one.
/// </summary>
public abstract class ViewBase : UserControl, IView
{
}
