namespace TMConcept.Core.Documents;

/// <summary>The read side of <see cref="DocumentTopics"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IDocumentTopics
{
    /// <summary>See <see cref="DocumentTopics.Topics"/>.</summary>
    IReadOnlyList<DocumentTopic> Topics { get; }

    /// <summary>See <see cref="DocumentTopics.CostUsd"/>.</summary>
    decimal CostUsd { get; }

    /// <summary>See <see cref="DocumentTopics.Cut"/>.</summary>
    bool Cut { get; }
}
