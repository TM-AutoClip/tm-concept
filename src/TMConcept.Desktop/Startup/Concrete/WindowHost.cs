using Avalonia.Controls;

namespace TMConcept.Desktop.Startup;

/// <summary>The window dialogs belong to (the main window, or the first-run / unlock window before it); one for the whole run.</summary>
public sealed class WindowHost : IWindowHost
{
    /// <inheritdoc />
    public Window? Active { get; set; }
}
