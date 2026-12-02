namespace TMConcept.Core.Styles;

/// <summary>The read side of <see cref="FontFileInfo"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IFontFileInfo
{
    /// <summary>The file.</summary>
    string Path { get; }

    /// <summary>Family name (the typographic one when the file has it, else the Windows family name).</summary>
    string Family { get; }

    /// <summary>Weight class (400 regular, 700 bold).</summary>
    int Weight { get; }

    /// <summary>Italic or oblique.</summary>
    bool Italic { get; }

    /// <summary>It covers Latin Extended-A (ğ ş ı İ: Turkish and the other Latin languages of the app).</summary>
    bool LatinExtended { get; }

    /// <summary>It covers Cyrillic.</summary>
    bool Cyrillic { get; }
}
