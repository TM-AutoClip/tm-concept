namespace TMConcept.Core.Styles;

/// <summary>The read side of <see cref="StyleOverlayResult"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IStyleOverlayResult
{
    /// <summary>The ASS text burned in at the mux (subtitles, progress bar, closing card text); <c>null</c> when there is nothing to draw.</summary>
    string? Ass { get; }

    /// <summary>The closing card, when the template shows one; the channel photo is laid over it by ffmpeg.</summary>
    EndCardLayout? Card { get; }
}
