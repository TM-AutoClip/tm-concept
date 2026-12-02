namespace TMConcept.Core.Media;

/// <summary>The read side of <see cref="FrameRegion"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IFrameRegion
{
    /// <summary>Left edge.</summary>
    double X { get; }

    /// <summary>Top edge.</summary>
    double Y { get; }

    /// <summary>Width.</summary>
    double Width { get; }

    /// <summary>Height.</summary>
    double Height { get; }
}
