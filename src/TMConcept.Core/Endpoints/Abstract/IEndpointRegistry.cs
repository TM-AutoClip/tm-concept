using Microsoft.Extensions.Logging;

namespace TMConcept.Core.Endpoints;

/// <summary>The contract of <see cref="EndpointRegistry"/> (code layout 3: every service of Core is bound to an interface and reached through it).</summary>
public interface IEndpointRegistry
{
    /// <summary>Raised after the list changed (loaded, saved, deleted).</summary>
    event EventHandler? Changed;

    /// <summary>Every saved endpoint (empty until <see cref="LoadAsync"/>).</summary>
    IReadOnlyList<LocalEndpoint> All { get; }

    /// <summary>An endpoint by id; null when unknown (deleted).</summary>
    LocalEndpoint? Find(Guid id);

    /// <summary>Reads the saved endpoints (after unlock, after a restore).</summary>
    Task LoadAsync(CancellationToken cancellationToken);

    /// <summary>Adds or replaces an endpoint.</summary>
    Task SaveAsync(LocalEndpoint endpoint, CancellationToken cancellationToken);

    /// <summary>Deletes an endpoint; step choices of its models show as no longer offered.</summary>
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}
