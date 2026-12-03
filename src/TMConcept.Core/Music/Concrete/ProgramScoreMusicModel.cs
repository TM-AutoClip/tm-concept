using TMConcept.Core.Models;

namespace TMConcept.Core.Music;

/// <summary>
/// "Program composes" as a music model (music 1): the app's own composer reads Turkish and English mood and style words
/// (<see cref="ScoreWords"/>), writes the asked length in whole bars, up to its own longest score (<see cref="ScoreRules.MaxSeconds"/>; review
/// of music 1: it declared the app's 900 s while the composer cut to 600 s, so a longer length is now planned as joined pieces), sings nothing
/// and has no settings of its own (its tempo comes from the prompt, the reference sound or the video's pace).
/// </summary>
public sealed class ProgramScoreMusicModel(CatalogModel catalog) : MusicModelBase(catalog)
{
    private static readonly MusicAbilities Facts = new(ScoreRules.MaxSeconds, MusicAbilities.NoShortest, MusicLengthKind.Asked, ["tr", "en"]);

    /// <inheritdoc />
    public override IMusicAbilities Abilities => Facts;

    /// <inheritdoc />
    protected override void Declare()
    {
        // No settings: the composer's choices come from the words.
    }
}
