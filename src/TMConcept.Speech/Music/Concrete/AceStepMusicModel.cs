using TMConcept.Core.Models;
using TMConcept.Core.Music;

namespace TMConcept.Speech.Music;

/// <summary>
/// ACE-Step 1.5 through rakkase (music 1; rakkase 51b1375's <c>docs/KULLANIM.md</c> and <c>araclar/denetle.py</c>, ACE-Step 1.5's README, read
/// on 3 Dec 2026): an English caption, 10–600 s as asked (the plan's <c>sure</c>), no negative prompt; words in 50+ languages with
/// <c>vocal_language</c> (Turkish too) and the tags below, which this version does not send yet (music 2). Its settings are plan fields:
/// the key (<c>ton</c>, empty = the model chooses), the time signature (<c>olcu</c>, a string: 2, 3, 4 or 6) and the flow's shift (<c>shift</c>,
/// (0, 5], rakkase's default 1.0). The steps are fixed at 8 (the turbo model; rakkase refuses others) and the turbo model has no guidance.
/// </summary>
public sealed class AceStepMusicModel(CatalogModel catalog) : MusicModelBase(catalog)
{
    private static readonly string[] Tonics = ["C", "C#", "D", "Eb", "E", "F", "F#", "G", "Ab", "A", "Bb", "B"];

    private readonly MusicAbilities _abilities = new(RakkasePlanRules.MaxSeconds, MusicAbilities.NoShortest, MusicLengthKind.Asked, MusicAbilities.EnglishOnly)
    {
        Lyrics = catalog.MusicLyrics,
        LyricTags = ["[Intro]", "[Verse 1]", "[Pre-Chorus]", "[Chorus]", "[Bridge]", "[Outro]", "[Instrumental]"],
    };

    /// <inheritdoc />
    public override IMusicAbilities Abilities => _abilities;

    /// <inheritdoc />
    protected override void Declare()
    {
        Choice("ton", "music.setting.key", string.Empty,
        [
            new MusicSettingOption(string.Empty, "music.setting.key.any", Translated: true),
            .. Tonics.SelectMany(t => new[] { new MusicSettingOption(t + " Major", t + " Major"), new MusicSettingOption(t + " Minor", t + " Minor") }),
        ]);
        Choice("olcu", "music.setting.meter", "4", new MusicSettingOption("2", "2/4"), new MusicSettingOption("3", "3/4"), new MusicSettingOption("4", "4/4"),
            new MusicSettingOption("6", "6/8"));
        Number("shift", "music.setting.shift", 0.5, 5, 0.5, 1, 1.0);
    }
}
