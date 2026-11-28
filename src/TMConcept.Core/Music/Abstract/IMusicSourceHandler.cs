using TMConcept.Core.Models;
using TMConcept.Core.Styles;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Music;

/// <summary>
/// One source of a video's background music (S2, 28 Nov 2026; until then a branch on <see cref="MusicSource"/> in six files): no music, a piece
/// of "Müziklerim", the ready library (with the Openverse search), music made by a local or an online model, or the user's own file. One class
/// per source, registered in DI; <see cref="IMusicSourceCatalog"/> gives the one of a source. Its check, its price, its model and its
/// preparation before anything is paid for are its own; the form only lists the sources and shows the parts they ask for
/// (<see cref="Inputs"/>). A new source = a new class.
/// </summary>
public interface IMusicSourceHandler
{
    /// <summary>The source it handles.</summary>
    MusicSource Source { get; }

    /// <summary>Its place in the form's list (smaller first).</summary>
    int Order { get; }

    /// <summary>The label's text key ("style.music.off").</summary>
    string LabelKey { get; }

    /// <summary>The parts of the form it uses.</summary>
    MusicInputs Inputs { get; }

    /// <summary>Whether the video gets music (false only for no music).</summary>
    bool Plays { get; }

    /// <summary>Whether the music is a file of the user's that the page checks before the start (the own file: missing or unreadable is a gap).</summary>
    bool UserFile { get; }

    /// <summary>What keeps the choice from being used (an own file without its path, generated music without its model…); empty = usable.</summary>
    IEnumerable<VideoStyleProblem> Check(VideoMusic music);

    /// <summary>The music model the choice makes its music with (the catalog's entry); null for a source that makes nothing or a model unknown.</summary>
    CatalogModel? Model(VideoMusic music);

    /// <summary>What a video of <paramref name="videoSeconds"/> pays for its music (only generated music costs; a local model nothing).</summary>
    decimal EstimateUsd(VideoMusic music, double videoSeconds);

    /// <summary>
    /// The music of a run, checked before anything is paid for: a file copied into <paramref name="work"/>, a library track or a generated
    /// piece to choose / make after the narration, or null for no music. Anything missing stops the video with <c>music</c>
    /// (<see cref="VideoException"/>, rule 17).
    /// </summary>
    Task<PreparedMusic?> PrepareAsync(VideoMusic music, string work, CancellationToken cancellationToken);

    /// <summary>The choice of the form with this source: the common parts and the parts it uses.</summary>
    VideoMusic Compose(MusicFormValues values);
}
