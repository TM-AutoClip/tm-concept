using Microsoft.Extensions.Logging;
using TMConcept.Core.Chat;
using TMConcept.Core.Costs;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;
using TMConcept.Core.Providers;
using TMConcept.Core.Runs;
using TMConcept.Core.Text;

namespace TMConcept.Core.Concepts;

/// <summary>Edits one concept with a model (code layout: callers depend on this contract).</summary>
public interface IConceptEditor
{
    /// <summary>The estimate of one edit of <paramref name="concept"/> (its content read) with <paramref name="model"/> at <paramref name="effort"/>.</summary>
    Task<CostEstimate> EstimateAsync(Profile profile, Concept concept, string instruction, CatalogModel model, string effort, CancellationToken cancellationToken);

    /// <summary>
    /// Asks for the edited concept; <paramref name="progress"/> gets the call's steps (sent, thinking, writing, done).
    /// </summary>
    Task<ConceptEditResult> EditAsync(Profile profile, Concept concept, string instruction, ResolvedModel model, IProgress<ChatProgress>? progress, CancellationToken cancellationToken);

    /// <summary>
    /// Keeps the instruction of an AI edit whose result the user saved as one of the profile's wishes; a failure is only logged (the save
    /// itself went through).
    /// </summary>
    Task KeepWishAsync(Guid profileId, string instruction);
}
