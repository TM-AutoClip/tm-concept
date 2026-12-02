using Avalonia.Controls;

namespace TMConcept.Desktop.Startup;

/// <summary>
/// The window dialogs belong to: the main window, or the first-run / unlock window before it (code layout 4, 0.1.87, B26: it was a service in
/// the Model folder without an interface).
/// </summary>
public interface IWindowHost
{
    /// <summary>The active top-level window.</summary>
    Window? Active { get; set; }
}
