using TMConcept.Core.Models;
using TMConcept.Core.Music;

namespace TMConcept.Speech.Music;

/// <summary>
/// What the DiffRhythm models share (music 1; DiffRhythm's README, read on 3 Dec 2026): the style prompt goes through MuQ-MuLan (English and
/// Chinese text); its negative style is a fixed "vocals" embedding, not a text the user writes; the app makes instrumental pieces only (words
/// need espeak-ng). Settings: the sampler's steps and its guidance strength (<c>infer.py</c>'s 32 and 4.0). Each model's own sealed class says
/// how its length comes about (<see cref="DiffRhythmFixedMusicModel"/>, <see cref="DiffRhythmAskedMusicModel"/>; review of music 1: one class
/// chose between the two by the catalog's length); <see cref="DiffRhythmGeneratorBase"/> chooses the class of a catalog entry. Music 2: the
/// style prompt is a short description (the README's examples: "Jazzy Nightclub Vibe", a scene in words): themes, genre, mood and
/// instruments; the README documents no tempo, key or structure for the text prompt.
/// </summary>
public abstract class DiffRhythmMusicModelBase(CatalogModel catalog, LocalMusicVariant variant) : LocalMusicModelBase(catalog, variant)
{
    /// <summary>The languages MuQ-MuLan reads a style prompt in.</summary>
    protected static IReadOnlyList<string> Languages { get; } = ["en", "zh"];

    /// <summary>The detail fields its style prompt reads.</summary>
    protected const MusicPromptField StyleFields = MusicAbilities.Described;

    private static readonly DescriptionMusicPromptStyle Description = new();

    /// <inheritdoc />
    protected sealed override IMusicPromptStyle PromptStyle => Description;

    /// <inheritdoc />
    protected sealed override void Declare()
    {
        Number("steps", "music.setting.steps", 16, 64, 2, 0, 32, "music.unit.steps");
        Number("cfg", "music.setting.cfg", 1, 10, 0.5, 1, 4.0);
    }
}
