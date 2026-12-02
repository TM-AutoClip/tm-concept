using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Chat;
using TMConcept.Core.Costs;
using TMConcept.Core.Interest;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;
using TMConcept.Core.Providers;
using TMConcept.Core.Runs;
using TMConcept.Core.Settings;
using TMConcept.Core.Text;

namespace TMConcept.Core.Concepts;

/// <summary>Suggests topics for a profile with a model and remembers which were picked (code layout: callers depend on this contract).</summary>
public interface ITopicSuggester
{
    /// <summary>The max_tokens setting (<see cref="AppSettings.TopicMaxOutputTokens"/>); the default when the settings cannot be read.</summary>
    Task<int> OutputMaxAsync(CancellationToken cancellationToken);

    /// <summary>The estimate of one press with <paramref name="model"/>.</summary>
    Task<CostEstimate> EstimateAsync(Profile profile, CatalogModel model, string focus, int count, string language, CancellationToken cancellationToken);

    /// <summary>
    /// Asks for <paramref name="count"/> topics (kept within <see cref="TopicLimits"/>); <paramref name="progress"/> gets the call's steps
    /// (sent, thinking, writing, done). The topics come back already kept as the profile's suggestions, with their ids.
    /// </summary>
    Task<TopicSuggestions> SuggestAsync(Profile profile, ResolvedModel model, string focus, int count, string language, IProgress<ChatProgress>? progress, CancellationToken cancellationToken);

    /// <summary>
    /// Marks the suggestions <paramref name="ids"/> as picked: a concept was made from each (release 3: it never comes again once that concept
    /// becomes a video; until then it is retryable through its concept).
    /// </summary>
    Task MarkPickedAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);
}
