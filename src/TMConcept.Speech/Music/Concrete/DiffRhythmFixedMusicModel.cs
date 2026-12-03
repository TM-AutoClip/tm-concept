using TMConcept.Core.Models;
using TMConcept.Core.Music;

namespace TMConcept.Speech.Music;

/// <summary>
/// A DiffRhythm model of one fixed length (music 1): the base models (95 s) and DiffRhythm 1.0 Full (285 s) make exactly their own length (the
/// catalog's <c>musicSeconds</c>; also their shortest); a shorter piece is cut, a longer length is joined from pieces.
/// </summary>
public sealed class DiffRhythmFixedMusicModel(CatalogModel catalog, LocalMusicVariant variant) : DiffRhythmMusicModelBase(catalog, variant)
{
    private readonly MusicAbilities _abilities = new(variant.MaxSeconds, variant.MaxSeconds, MusicLengthKind.Fixed, Languages) { Fields = StyleFields };

    /// <inheritdoc />
    public override IMusicAbilities Abilities => _abilities;
}
