using TMConcept.Speech.Music;

namespace TMConcept.Tests;

/// <summary>A local music family's generator that only names its family (the components need nothing else of it).</summary>
internal sealed class FamilyOnly(LocalMusicFamily family) : ILocalMusicFamilyGenerator
{
    /// <inheritdoc />
    public LocalMusicFamily Family { get; } = family;
}
