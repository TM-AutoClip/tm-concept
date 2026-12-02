using Avalonia.Controls;
using Microsoft.Extensions.Logging;

namespace TMConcept.Desktop.Os;

/// <summary>The contract of <see cref="TaskbarIcon"/>: the app's own taskbar identity of a window (Windows).</summary>
public interface ITaskbarIcon
{
    /// <summary>Once the window is open and the UI thread is free, gives it the app's taskbar identity (logged).</summary>
    void ApplyWhenOpen(Window window, ILogger logger);

    /// <summary>Gives the window the id and its relaunch properties. 0 = done (also elsewhere than Windows, where there is nothing to do).</summary>
    int Apply(IntPtr window);
}
