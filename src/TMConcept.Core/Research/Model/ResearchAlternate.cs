namespace TMConcept.Core.Research;

/// <summary>The same article in another language (from Wikipedia's language links): its language, title and address.</summary>
public sealed record ResearchAlternate(string Language, string Title, string Url) : IResearchAlternate;
