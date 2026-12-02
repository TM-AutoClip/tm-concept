namespace TMConcept.Core.Concepts;

/// <summary>The store wrote a concept's text; <paramref name="Title"/> and <paramref name="Summary"/> are null when only the text changed.</summary>
public readonly record struct ConceptTextWrite(Guid Id, string? Title, string? Summary, string Content);
