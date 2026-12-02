namespace TMConcept.Core.Styles;

/// <summary>The read side of <see cref="VideoPalette"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IVideoPalette
{
    /// <summary>Stable id stored in a template ("amber-navy"); the interface names it with the key <c>style.palette.&lt;id&gt;</c>.</summary>
    string Id { get; }

    /// <summary>Page background.</summary>
    string Background { get; }

    /// <summary>Cards, bands and panels.</summary>
    string Surface { get; }

    /// <summary>The main accent.</summary>
    string Accent { get; }

    /// <summary>The second accent.</summary>
    string Accent2 { get; }

    /// <summary>Text.</summary>
    string Text { get; }

    /// <summary>Quiet text and lines.</summary>
    string Muted { get; }

    /// <summary>A light palette (dark text on a light background).</summary>
    bool Light { get; }
}
