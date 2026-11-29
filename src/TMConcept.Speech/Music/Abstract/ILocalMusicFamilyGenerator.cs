namespace TMConcept.Speech.Music;

/// <summary>
/// A local music family's generator as the family's other parts see it (S8, 29 Nov 2026): the components (environment, source, weights) are
/// made for the families whose generators are registered in DI, so the list of families is written once, in the registrations; there is no
/// second list of them to forget (<c>LocalMusicFamilies.All</c> before).
/// </summary>
public interface ILocalMusicFamilyGenerator
{
    /// <summary>The family it runs.</summary>
    LocalMusicFamily Family { get; }
}
