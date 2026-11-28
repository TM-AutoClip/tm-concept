using TMConcept.Core.Models;
using TMConcept.Core.Styles;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Music;

/// <summary>
/// The asset record line of a video's music (F15; on the music step until S2, 28 Nov 2026): the user's own file, a library or Openverse track,
/// or a generated piece. Pure: it only shapes the line.
/// </summary>
public static class MusicAssetEntries
{
    /// <summary>The line of the user's own file (its licence is the user's).</summary>
    public static AssetEntry Own(VideoMusic music, string? file)
    {
        ArgumentNullException.ThrowIfNull(music);
        return new AssetEntry
        {
            Kind = AssetKinds.Music,
            Name = Path.GetFileNameWithoutExtension(file ?? string.Empty),
            License = AssetLicenses.OwnFile,
            Attribution = Cut(music.Attribution),
        };
    }

    /// <summary>The line of a library or Openverse track: its source, creator, licence and attribution.</summary>
    public static AssetEntry Track(MusicTrack track, string file)
    {
        ArgumentNullException.ThrowIfNull(track);
        return new AssetEntry
        {
            Kind = AssetKinds.Music,
            Name = track.Title.Trim().Length > 0 ? track.Title.Trim() : Path.GetFileNameWithoutExtension(file),
            Artist = track.Artist.Trim(),
            SourceUrl = track.PageUrl.Trim(),
            License = track.License.Trim(),
            Attribution = Cut(track.Attribution),
        };
    }

    /// <summary>The line of generated music: "generated: &lt;model&gt;, &lt;licence&gt;".</summary>
    public static AssetEntry Generated(CatalogModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        var license = model.Provider == ModelProviders.Local
            ? (model.License.Length > 0 ? model.License.ToUpperInvariant() : "unknown")
            : model.Provider + " terms of use";
        return new AssetEntry
        {
            Kind = AssetKinds.Music,
            Name = "Generated music",
            Artist = model.Name,
            License = AssetLicenses.GeneratedPrefix + " " + model.Name + ", " + license,
            SourceUrl = model.LicenseUrl,
        };
    }

    private static string Cut(string attribution)
    {
        var text = attribution.Trim();
        return text.Length > MusicMixDefaults.AttributionMax ? text[..MusicMixDefaults.AttributionMax] : text;
    }
}
