using TMConcept.Core.Keys;

namespace TMConcept.Core.Models;

/// <summary>The common part of the key sources (<see cref="IOriginKeySource"/>): the ready and the missing outcome.</summary>
public abstract class OriginKeySourceBase : IOriginKeySource
{
    /// <inheritdoc />
    public abstract ModelOrigin Origin { get; }

    /// <inheritdoc />
    public abstract Task<ResolveOutcome> ResolveAsync(string step, StepModelChoice choice, CatalogModel model, StepOptions options,
        CancellationToken cancellationToken);

    /// <summary>The model is ready with <paramref name="key"/> and <paramref name="effort"/>.</summary>
    protected static ResolveOutcome Ready(CatalogModel model, ApiKey key, string effort) => new(new ResolvedModel(model, key, effort), MissingReason.None, string.Empty);

    /// <summary>The model is not ready: <paramref name="reason"/>, with the message <paramref name="detail"/>.</summary>
    protected static ResolveOutcome Missing(MissingReason reason, string detail) => new(null, reason, detail);
}
