using TMConcept.Core.Models;
using TMConcept.Core.Music;

namespace TMConcept.Speech.Music;

/// <summary>
/// DiffRhythm 1.2 Full (music 1): makes the asked length from <see cref="DiffRhythmModels.FullShortestSeconds"/> (its shortest: the script
/// makes 96 s for anything shorter) up to <see cref="DiffRhythmModels.FullSeconds"/>; a longer length is joined from pieces.
/// </summary>
public sealed class DiffRhythmAskedMusicModel(CatalogModel catalog, LocalMusicVariant variant) : DiffRhythmMusicModelBase(catalog, variant)
{
    private readonly MusicAbilities _abilities = new(variant.MaxSeconds, DiffRhythmModels.FullShortestSeconds, MusicLengthKind.Asked, Languages) { Fields = StyleFields };

    /// <inheritdoc />
    public override IMusicAbilities Abilities => _abilities;
}
