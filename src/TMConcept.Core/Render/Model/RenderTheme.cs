namespace TMConcept.Core.Render;

/// <summary>Colors of the video (#rrggbb).</summary>
public sealed class RenderTheme : IRenderTheme
{
    /// <summary>Background.</summary>
    public string Background { get; set; } = "#0B1633";

    /// <summary>Accent.</summary>
    public string Accent { get; set; } = "#FFB224";

    /// <summary>Text.</summary>
    public string Text { get; set; } = "#FFFFFF";
}
