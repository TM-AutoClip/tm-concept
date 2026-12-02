namespace TMConcept.Core.Styles;

/// <summary>The read side of <see cref="PaletteCheckResult"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IPaletteCheckResult
{
    /// <summary>Blocking problems (a colour that is not one, text that cannot be read).</summary>
    IReadOnlyList<PaletteIssue> Errors { get; }

    /// <summary>Weak contrasts worth a look (accent, quiet text).</summary>
    IReadOnlyList<PaletteIssue> Warnings { get; }

    /// <summary>Contrast of the text on the background (0 when a colour is not valid).</summary>
    double TextContrast { get; }

    /// <summary>The palette can be used.</summary>
    bool Ok { get; }
}
