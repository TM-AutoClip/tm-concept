namespace TMConcept.Core.Media;

/// <summary>The read side of <see cref="FramePixels"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IFramePixels
{
    /// <summary>Width in pixels.</summary>
    int Width { get; }

    /// <summary>Height in pixels.</summary>
    int Height { get; }

    /// <summary>The pixels (red, green, blue), <c>Width × Height × 3</c> bytes.</summary>
    ReadOnlyMemory<byte> Rgb { get; }
}
