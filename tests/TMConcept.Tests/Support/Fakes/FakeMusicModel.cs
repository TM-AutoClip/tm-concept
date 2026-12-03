using TMConcept.Core.Models;
using TMConcept.Core.Music;

namespace TMConcept.Tests.Fakes;

/// <summary>
/// A music model of the tests (music 1): the abilities given (by default the catalog's fixed length, otherwise any length up to the app's
/// longest; joined, any language, every detail field read as a description (music 2), words when the catalog says the model sings them) and the
/// settings the test declares through <see cref="AddNumber"/>, <see cref="AddChoice"/> and <see cref="AddToggle"/> while the model declares
/// (none by default).
/// </summary>
internal sealed class FakeMusicModel(CatalogModel catalog, IMusicAbilities? abilities = null, Action<FakeMusicModel>? declare = null) : MusicModelBase(catalog)
{
    /// <summary>Every detail field of the prompt form (music 2).</summary>
    public const MusicPromptField AllFields = MusicPromptField.Themes | MusicPromptField.Exclusions | MusicPromptField.Genre | MusicPromptField.Mood
        | MusicPromptField.Instruments | MusicPromptField.Tempo | MusicPromptField.Key | MusicPromptField.Vocal | MusicPromptField.Structure;

    /// <summary>The abilities of a model that makes any asked length at once and reads every detail field as words (music 2).</summary>
    public static MusicAbilities Anything { get; } = new(MusicGenerationRules.MaxSeconds, MusicAbilities.NoShortest, MusicLengthKind.Asked, MusicAbilities.AnyLanguage)
    {
        Fields = AllFields,
        KeepsUnknownTags = true,
    };

    private static readonly DescriptionMusicPromptStyle Description = new();

    /// <inheritdoc />
    /// <remarks>
    /// Without given abilities: a catalog entry of a fixed length (Lyria 3 Clip) makes that length, any other any length at once; it sings
    /// words when the catalog entry does (SongGeneration, YuE).
    /// </remarks>
    public override IMusicAbilities Abilities { get; } = abilities
        ?? (catalog.MusicSeconds > 0
            ? new MusicAbilities(catalog.MusicSeconds, catalog.MusicSeconds, MusicLengthKind.Fixed, MusicAbilities.AnyLanguage) { Fields = AllFields }
            : Anything with { Lyrics = catalog.MusicLyrics });

    /// <summary>Declares a number setting (only from the declare callback).</summary>
    public void AddNumber(string key, double min, double max, double step, int decimals, double recommended) =>
        Number(key, "music.setting." + key, min, max, step, decimals, recommended);

    /// <summary>Declares a choice setting (only from the declare callback).</summary>
    public void AddChoice(string key, string recommended, params string[] values) =>
        Choice(key, "music.setting." + key, recommended, [.. values.Select(v => new MusicSettingOption(v, v))]);

    /// <summary>Declares an on/off setting (only from the declare callback).</summary>
    public void AddToggle(string key, bool recommended) => Toggle(key, "music.setting." + key, recommended);

    /// <inheritdoc />
    protected override IMusicPromptStyle PromptStyle => Description;

    /// <inheritdoc />
    protected override void Declare() => declare?.Invoke(this);
}
