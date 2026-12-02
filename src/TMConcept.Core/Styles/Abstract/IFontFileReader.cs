namespace TMConcept.Core.Styles;

/// <summary>The contract of <see cref="FontFileReader"/>: the family, weight, slant and script coverage of a font file.</summary>
public interface IFontFileReader
{
    /// <summary>The facts of the font file at <paramref name="path"/>; null when it is not a usable TrueType / OpenType file.</summary>
    FontFileInfo? Read(string path);

    /// <summary>The facts of the font in <paramref name="stream"/> (<paramref name="path"/> is its name for the result).</summary>
    FontFileInfo? Read(Stream stream, string path);
}
