namespace TMConcept.Core.Render;

/// <summary>The read side of <see cref="RenderPixel"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IRenderPixel
{
    /// <summary>The buffer's width in art pixels (480 across, 270 upright).</summary>
    int Width { get; }

    /// <summary>The buffer's height in art pixels (270 across, 480 upright).</summary>
    int Height { get; }

    /// <summary>Steps a second of the pixel layer and of the pixel transitions.</summary>
    int Steps { get; }

    /// <summary>The height of a row of the blocks transition, in art pixels.</summary>
    int Block { get; }

    /// <summary>The colour ramps, dark to light, by palette token (<c>background</c>, <c>surface</c>, <c>accent</c>, <c>accent2</c>, <c>text</c>, <c>muted</c>); the middle colour of each is the palette's own.</summary>
    Dictionary<string, List<string>> Ramps { get; }
}
