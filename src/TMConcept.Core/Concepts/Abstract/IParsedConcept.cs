namespace TMConcept.Core.Concepts;

/// <summary>The read side of <see cref="ParsedConcept"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IParsedConcept
{
    /// <summary>See <see cref="ParsedConcept.Title"/>.</summary>
    string Title { get; }

    /// <summary>See <see cref="ParsedConcept.Summary"/>.</summary>
    string Summary { get; }

    /// <summary>See <see cref="ParsedConcept.Content"/>.</summary>
    string Content { get; }

    /// <summary>The document numbers the concept names.</summary>
    IReadOnlyList<int> Sources { get; }

    /// <summary>The concept type the model answered in "tur" (release 3; unchecked here, empty when none: the generator checks it against the catalog).</summary>
    string ConceptType { get; }
}
