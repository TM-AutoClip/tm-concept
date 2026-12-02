using System.Text.Json;
using System.Text.RegularExpressions;
using TMConcept.Core.Render;

namespace TMConcept.Core.Music;

/// <summary>
/// The ready library's catalog, embedded in the app (code layout 2: a service from DI, it reads the embedded file; was a static class).
/// </summary>
public interface IMusicCatalog
{
    /// <summary>The embedded catalog.</summary>
    MusicCatalogFile Shipped { get; }

    /// <summary>Reads a catalog; <see cref="InvalidDataException"/> when it cannot be read or its format is not this app's.</summary>
    MusicCatalogFile Parse(string json);

    /// <summary>
    /// What is wrong with a catalog (empty = usable): a version that is not a folder name, a doubled id, a file address off
    /// <see cref="MusicLibraryRules.Host"/> or not HTTPS, a SHA-256 that is not 64 hex digits, a file name that is not a plain name, another
    /// licence than CC BY 4.0, no attribution, a tag outside <see cref="MusicTags"/>.
    /// </summary>
    IReadOnlyList<string> Problems(MusicCatalogFile file);
}
