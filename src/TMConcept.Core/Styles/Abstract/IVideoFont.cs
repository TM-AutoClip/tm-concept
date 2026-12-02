namespace TMConcept.Core.Styles;

/// <summary>The read side of <see cref="VideoFont"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IVideoFont
{
    /// <summary>Stable id stored in a template ("fira-sans"; "system:Times New Roman" for an installed font).</summary>
    string Id { get; }

    /// <summary>The family name inside the font file (CSS <c>font-family</c>, ASS <c>Fontname</c>); also its display name.</summary>
    string Family { get; }

    /// <summary>File name of the regular weight (a full path for an installed font).</summary>
    string RegularFile { get; }

    /// <summary>File name of the bold weight; <c>null</c> when the font has a single weight (display faces).</summary>
    string? BoldFile { get; }

    /// <summary>SPDX licence id ("system" for an installed font: its own licence, the file never leaves the computer).</summary>
    string Licence { get; }

    /// <summary>Folder in github.com/google/fonts the files and the licence (OFL.txt) come from; the folder of an installed font.</summary>
    string Source { get; }

    /// <summary>The font draws Cyrillic (checked in its character map); others fall back to <see cref="VideoFonts.CyrillicFallbackId"/>.</summary>
    bool Cyrillic { get; }

    /// <summary>File name of the italic; <c>null</c> when there is none (the renderer slants the regular one).</summary>
    string? ItalicFile { get; }

    /// <summary>File name of the bold italic; <c>null</c> when there is none.</summary>
    string? BoldItalicFile { get; }

    /// <summary>A font installed on this computer, not shipped with the app.</summary>
    bool Installed { get; }
}
