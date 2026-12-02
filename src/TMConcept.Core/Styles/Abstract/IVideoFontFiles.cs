namespace TMConcept.Core.Styles;

/// <summary>The contract of <see cref="VideoFontFiles"/>: the font files of the video fonts, embedded in the program.</summary>
public interface IVideoFontFiles
{
    /// <summary>The files of a font: the regular weight, then the bold, italic and bold italic ones it has.</summary>
    IReadOnlyList<string> Files(VideoFont font);

    /// <summary>The name a file has in the copied folder.</summary>
    string Name(string file);

    /// <summary>The CSS <c>format()</c> of a font file.</summary>
    string Format(string file);

    /// <summary>Opens a font file; <see cref="InvalidOperationException"/> when the program does not carry it.</summary>
    Stream Open(string fileName);

    /// <summary>Whether the program carries the file.</summary>
    bool Exists(string fileName);

    /// <summary>Writes the font's files into <paramref name="folder"/> (a file of the same size is left as it is).</summary>
    void CopyTo(VideoFont font, string folder);
}
