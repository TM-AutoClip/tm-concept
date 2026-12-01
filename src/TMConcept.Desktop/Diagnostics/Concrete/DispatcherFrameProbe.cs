using Avalonia.Threading;

namespace TMConcept.Desktop.Diagnostics;

/// <summary>
/// <see cref="IFrameProbe"/> through the window's dispatcher: an empty job at <see cref="DispatcherPriority.Render"/> runs after the layout
/// and the render pass that were already waiting (both are queued at that priority or above when the page changed), so it ends at the first
/// frame that shows the change.
/// </summary>
public sealed class DispatcherFrameProbe : IFrameProbe
{
    /// <inheritdoc />
    public Task NextFrameAsync() => Dispatcher.UIThread.InvokeAsync(static () => { }, DispatcherPriority.Render).GetTask();
}
