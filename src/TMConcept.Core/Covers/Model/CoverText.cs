using TMConcept.Core.Images;

namespace TMConcept.Core.Covers;

/// <summary>
/// The text model's cover (plan 0.1.93), checked by <see cref="CoverWriterBase"/>: the hook the program writes on the picture (at most
/// <see cref="CoverWriterBase.HookWordsMax"/> words, not the title again), the picture's prompt (it ends with "no text": the image model draws
/// no letters), the band the hook goes in and the band the subject sits in (never the same).
/// </summary>
public sealed record CoverText(string Hook, string ImagePrompt, TextZone Layout, TextZone RiskZone) : ICoverText;
