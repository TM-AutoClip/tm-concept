using TMConcept.Core.Models;
using TMConcept.Core.Styles;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Music;

/// <summary>The contract of <see cref="MusicAssetEntries"/> (code layout 3, 0.1.86: was a static class; now a service of the app's container).</summary>
public interface IMusicAssetEntries
{
    /// <summary>The line of the user's own file (its licence is the user's).</summary>
    AssetEntry Own(VideoMusic music, string? file);

    /// <summary>The line of a library or Openverse track: its source, creator, licence and attribution.</summary>
    AssetEntry Track(MusicTrack track, string file);

    /// <summary>The line of generated music: "generated: &lt;model&gt;, &lt;licence&gt;".</summary>
    AssetEntry Generated(CatalogModel model);
}
