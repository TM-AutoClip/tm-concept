namespace TMConcept.Core.Styles;

/// <summary>The read side of <see cref="SubtitleEdge"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface ISubtitleEdge
{
    /// <summary>Outline colour (<c>&amp;HAABBGGRR</c>).</summary>
    string Outline { get; }

    /// <summary>Shadow colour (<c>&amp;HAABBGGRR</c>).</summary>
    string Back { get; }

    /// <summary>Outline width in pixels of the video.</summary>
    int Width { get; }

    /// <summary>Shadow distance in pixels (0 = none).</summary>
    int Shadow { get; }
}
