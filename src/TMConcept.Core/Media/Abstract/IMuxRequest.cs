namespace TMConcept.Core.Media;

/// <summary>The read side of <see cref="MuxRequest"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IMuxRequest
{
    /// <summary>The engine's video without sound.</summary>
    string SilentVideo { get; }

    /// <summary>The narration clips, each at its scene's start (none = no narration).</summary>
    IReadOnlyList<MuxClip> Narration { get; }

    /// <summary>What is drawn over the video (<see cref="MuxOverlay.None"/> = nothing).</summary>
    MuxOverlay Overlay { get; }

    /// <summary>Background music under the narration (0.1.44), or <c>null</c>.</summary>
    MuxMusic? Music { get; }

    /// <summary>The starts of the scenes with a soft transition (a fade through black).</summary>
    IReadOnlyList<long> FadesMs { get; }

    /// <summary>The file written.</summary>
    string Output { get; }
}
