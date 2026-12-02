namespace TMConcept.Core.Render;

/// <summary>The read side of <see cref="RenderFontFace"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IRenderFontFace
{
    /// <summary>The file, relative to the project (<c>fonts/Tinos-Italic.ttf</c>).</summary>
    string File { get; }

    /// <summary>CSS weight: "400", "700", or "100 900" for a single-weight font (no fake bold is drawn).</summary>
    string Weight { get; }

    /// <summary>CSS style: "normal" or "italic".</summary>
    string Style { get; }

    /// <summary>CSS format: "truetype" or "opentype".</summary>
    string Format { get; }
}
