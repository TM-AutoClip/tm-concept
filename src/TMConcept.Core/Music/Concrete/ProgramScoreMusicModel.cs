using TMConcept.Core.Models;

namespace TMConcept.Core.Music;

/// <summary>
/// "Program composes" as a music model (music 1): the app's own composer reads Turkish and English mood and style words
/// (<see cref="ScoreWords"/>), writes the asked length in whole bars, up to its own longest score (<see cref="ScoreRules.MaxSeconds"/>; review
/// of music 1: it declared the app's 900 s while the composer cut to 600 s, so a longer length is now planned as joined pieces), sings nothing
/// and has no settings of its own (its tempo comes from the prompt, the reference sound or the video's pace). Music 2: it reads the genre,
/// mood and theme words (Turkish or English) and the tempo as a number of its own.
/// </summary>
public sealed class ProgramScoreMusicModel(CatalogModel catalog) : MusicModelBase(catalog)
{
    private static readonly MusicAbilities Facts = new(ScoreRules.MaxSeconds, MusicAbilities.NoShortest, MusicLengthKind.Asked, ["tr", "en"])
    {
        Fields = MusicPromptField.Themes | MusicPromptField.Genre | MusicPromptField.Mood | MusicPromptField.Tempo,
    };

    private static readonly CaptionMusicPromptStyle Words = new();

    /// <inheritdoc />
    public override IMusicAbilities Abilities => Facts;

    /// <inheritdoc />
    protected override IMusicPromptStyle PromptStyle => Words;

    /// <inheritdoc />
    protected override void Declare()
    {
        // No settings: the composer's choices come from the words.
    }
}
