using TMConcept.Core.Tools;

namespace TMConcept.Speech.Music;

/// <summary>
/// One catalog model of a local music family (28 Nov 2026: a checkpoint of one of <see cref="LocalMusicFamilies"/>). Its files are pinned downloads whose
/// <see cref="ToolArchive.ExecutablePath"/> is their path inside the family's model folder: its own files under <see cref="Folder"/>, files it
/// shares with other models of its family (MAGNeT's T5 text encoder) under <see cref="SharedFolder"/>, downloaded once for all of them.
/// </summary>
/// <param name="Id">Its catalog id (<c>local.json</c>; its weights component is <c>music.&lt;id&gt;</c>).</param>
/// <param name="Folder">Its own folder inside the family's model folder.</param>
/// <param name="MaxSeconds">
/// The longest piece it makes at once (its model's <see cref="Core.Music.IMusicAbilities.MaxSeconds"/>). Only a model that makes exactly this
/// length (MAGNeT, DiffRhythm's base models, DiffRhythm 1.0 Full) has the same <c>musicSeconds</c> in the catalog. One piece is asked at
/// most this; a longer length (up to <see cref="Core.Music.MusicGenerationRules.MaxSeconds"/>) is joined from pieces, except a sung one (one
/// piece, a longer video loops it). A length a catalog name gives is this one (music 1 review: the names still said the old 120 s limit).
/// </param>
/// <param name="Files">Every file it needs, pinned by commit, SHA-256 and size.</param>
/// <param name="SharedFolder">The folder of the files it shares with other models of its family; empty when none.</param>
/// <param name="RunOptions">The arguments of its own its family's script reads (<see cref="LocalMusicOption"/>); null when none.</param>
public sealed record LocalMusicVariant(string Id, string Folder, int MaxSeconds, IReadOnlyList<ToolArchive> Files, string SharedFolder = "",
    IReadOnlyList<LocalMusicOption>? RunOptions = null) : ILocalMusicVariant
{
    /// <summary>The arguments of its own its family's script reads (empty when none).</summary>
    public IReadOnlyList<LocalMusicOption> Options => RunOptions ?? [];

    /// <summary>
    /// The languages the model sings (music 2, ISO 639-1; its README); empty = the family's model class says it (one language list for the
    /// whole family) or the model sings nothing.
    /// </summary>
    public IReadOnlyList<string> Sings { get; init; } = [];
}
