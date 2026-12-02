namespace TMConcept.Core.Styles;

/// <summary>The contract of <see cref="SystemFonts"/>: the fonts installed on this computer that a template may use.</summary>
public interface ISystemFonts
{
    /// <summary>The installed fonts, by family name (read on first use).</summary>
    IReadOnlyList<VideoFont> Installed { get; }

    /// <summary>The id of an installed family.</summary>
    string Id(string family);

    /// <summary>An installed font by id; <c>null</c> when the id is not an installed font's or the font is not on this computer.</summary>
    VideoFont? Find(string? id);

    /// <summary>The usable families in <paramref name="folders"/> (searched with their sub folders; a missing folder is skipped).</summary>
    IReadOnlyList<VideoFont> Scan(IEnumerable<string> folders);

    /// <summary>The font folders of this system.</summary>
    IReadOnlyList<string> Folders();
}
