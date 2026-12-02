namespace TMConcept.Core.Interest;

/// <summary>
/// One theme of a channel's interest: its word (or the title, for a theme of one video), its share of the listed themes in percent (0 for a
/// low-interest theme) and an example title (empty when the label is the title).
/// </summary>
public sealed record InterestTheme(string Label, int Percent, string Example) : IInterestTheme;
