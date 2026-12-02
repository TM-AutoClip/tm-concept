namespace TMConcept.Core.Media;

/// <summary>The read side of <see cref="MuxOverlay"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IMuxOverlay
{
    /// <summary>The ASS file burned in (a file name inside the mux folder), or <c>null</c>.</summary>
    string? AssFile { get; }

    /// <summary>A folder inside the mux folder with the fonts the ASS file names (libass loads them), or <c>null</c>.</summary>
    string? FontsFolder { get; }

    /// <summary>A round picture laid over the video, or <c>null</c>.</summary>
    MuxPhoto? Photo { get; }
}
