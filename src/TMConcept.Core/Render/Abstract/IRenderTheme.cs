namespace TMConcept.Core.Render;

/// <summary>The read side of <see cref="RenderTheme"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IRenderTheme
{
    /// <summary>Background.</summary>
    string Background { get; }

    /// <summary>Accent.</summary>
    string Accent { get; }

    /// <summary>Text.</summary>
    string Text { get; }
}
