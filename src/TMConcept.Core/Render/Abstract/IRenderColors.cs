namespace TMConcept.Core.Render;

/// <summary>The read side of <see cref="RenderColors"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IRenderColors
{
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
}
