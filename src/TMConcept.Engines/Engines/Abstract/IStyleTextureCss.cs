namespace TMConcept.Engines.Engines;

/// <summary>The texture layer of a style on the HyperFrames page: one still, faint layer over the whole picture.</summary>
public interface IStyleTextureCss
{
    /// <summary>The element of the layer (placed right after the root element), or empty when the token draws nothing.</summary>
    string Element(string? texture);

    /// <summary>The page style of the layer for <paramref name="texture"/> ("paper", "grain", "scanlines", "halftone", "grid"); empty for none.</summary>
    string Css(string? texture);
}
