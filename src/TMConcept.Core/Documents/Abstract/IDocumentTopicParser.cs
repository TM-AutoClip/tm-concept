using System.Text.Json.Nodes;
using TMConcept.Core.Chat;
using TMConcept.Core.Concepts;
using TMConcept.Core.Text;

namespace TMConcept.Core.Documents;

/// <summary>The contract of <see cref="DocumentTopicParser"/> (code layout 3, 0.1.86: was a static class; now a service of the app's container).</summary>
public interface IDocumentTopicParser
{
    /// <summary>The topics of <paramref name="answer"/>; null when it holds no topic list at all (not readable).</summary>
    IReadOnlyList<DocumentTopic>? Parse(string? answer, DocumentGrounding grounding, int count);
}
