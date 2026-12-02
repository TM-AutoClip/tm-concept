using TMConcept.Core.Chat;
using TMConcept.Core.Providers;
using TMConcept.Core.Runs;

namespace TMConcept.Core.Concepts;

/// <summary>The model call of one concept batch and the reading of its answer (0.1.88, big classes 3: a part of the concept generator).</summary>
public interface IConceptBatchCall
{
    /// <summary>
    /// Sends <paramref name="prompt"/> and reads the concepts of the answer; an answer without one readable concept is asked again (at most
    /// twice). Every attempt is charged to <paramref name="run"/> and tells <paramref name="unreadable"/> how many of its items could not be
    /// read (also an attempt before a failure). Returns the read answer and the cut-off failure when the answer was cut (its complete concepts
    /// are kept; the run ends after this batch).
    /// </summary>
    Task<(ConceptParseResult Parsed, ProviderException? Cut)> AskAsync(IChatClient client, ConceptRequest request, Run run, ConceptPrompt prompt,
        int maxTokens, string label, ConceptCallPlace place, IProgress<ConceptCallProgress>? live, Action<int> unreadable, CancellationToken cancellationToken);
}
