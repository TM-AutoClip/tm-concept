namespace TMConcept.Desktop.Diagnostics;

/// <summary>
/// Waits for the window's next drawn frame (0.1.80, Ö1): the timing steps that end "when the user sees it" (<c>page.&lt;name&gt;.rendered</c>,
/// <c>concepts.approve</c>) end here, so the time of measuring and drawing the page is in them, not only the view model's work.
/// </summary>
public interface IFrameProbe
{
    /// <summary>Completes after the layout and the render pass that follow the call (on the window's thread).</summary>
    Task NextFrameAsync();
}
