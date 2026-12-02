using TMConcept.Core.Music;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// A music source in the music form (0.1.45): its handler (S2, 28 Nov 2026), its label, and whether it can be chosen now (the library only once
/// installed).
/// </summary>
public sealed record MusicSourceChoice(IMusicSourceHandler Handler, string Label, bool Enabled) : IMusicSourceChoice
{
    /// <summary>The source's stored number.</summary>
    public int Value => (int)Handler.Source;
}
