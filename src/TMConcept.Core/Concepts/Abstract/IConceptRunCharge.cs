using TMConcept.Core.Chat;
using TMConcept.Core.Runs;

namespace TMConcept.Core.Concepts;

/// <summary>What a concept run's calls cost, added to its run row (0.1.88, big classes 3: a part of the concept generator).</summary>
public interface IConceptRunCharge
{
    /// <summary>Adds a call's <paramref name="usage"/> (and the provider's <paramref name="reported"/> price when it gave one) to <paramref name="run"/>.</summary>
    void Charge(Run run, ConceptRequest request, ChatUsage usage, decimal? reported);

    /// <summary>
    /// A call canceled while it ran: the provider may bill the prompt (and what was written so far, which is not known here), so at least the
    /// prompt is counted, as an estimate, and the month's spending does not miss the call.
    /// </summary>
    void ChargeCanceled(Run run, ConceptRequest request, string system, string user);
}
