using TMConcept.Core.Documents;

namespace TMConcept.Core.Concepts;

/// <summary>The read side of <see cref="DocumentBrief"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IDocumentBrief
{
    /// <summary>The subject (empty = what the documents hold).</summary>
    string Subject { get; }

    /// <summary>How many concepts without topics.</summary>
    int Requested { get; }

    /// <summary>The chosen documents (empty = all ready ones of the profile; 0.1.27: set again after the missing pages were read).</summary>
    IReadOnlyList<Guid> DocumentIds { get; }

    /// <summary>The ticked topics, one concept each (null = none).</summary>
    IReadOnlyList<string>? TopicList { get; }

    /// <summary>Where a run without a subject starts reading each document (0–1).</summary>
    double Phase { get; }

    /// <summary>Only the passages on these pages of the chosen PDFs are used (0.1.24; null = every page; passages without a page always count).</summary>
    DocumentPageRange? Pages { get; }

    /// <summary>The notes of "read everything" (0.1.24, <see cref="DocumentDigester"/>): the concepts are grounded in them instead of the stored passages (null = the passages, as before).</summary>
    IReadOnlyList<DocumentChunk>? Digest { get; }

    /// <summary>See <see cref="DocumentBrief.Count"/>.</summary>
    int Count { get; }

    /// <summary>See <see cref="DocumentBrief.ExtraPrompt"/>.</summary>
    string ExtraPrompt { get; }

    /// <summary>See <see cref="DocumentBrief.Grounded"/>.</summary>
    bool Grounded { get; }
}
