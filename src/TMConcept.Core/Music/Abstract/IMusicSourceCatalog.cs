using TMConcept.Core.Styles;

namespace TMConcept.Core.Music;

/// <summary>The music sources registered in DI (S2, 28 Nov 2026), in the form's order, and the one of a source.</summary>
public interface IMusicSourceCatalog
{
    /// <summary>Every source, in the form's order.</summary>
    IReadOnlyList<IMusicSourceHandler> All { get; }

    /// <summary>The handler of <paramref name="source"/>; null for a value no handler knows (a damaged record or a newer version's source).</summary>
    IMusicSourceHandler? Find(MusicSource source);

    /// <summary>
    /// Whether a video of <paramref name="settings"/> has music: a known source that plays, or an unknown one (the music step then stops the
    /// video and says so, as before S2).
    /// </summary>
    bool Plays(IMusicSettings? settings);
}
