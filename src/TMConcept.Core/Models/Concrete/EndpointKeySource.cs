using TMConcept.Core.Endpoints;
using TMConcept.Core.Keys;

namespace TMConcept.Core.Models;

/// <summary>
/// A model of a local server the user added (<see cref="ModelOrigin.Endpoint"/>): no API key row; the synthetic key carries the endpoint's
/// optional token (empty = no header) and its name as the label a run keeps. No effort levels on a local server. A deleted server makes the
/// model unknown.
/// </summary>
public sealed class EndpointKeySource(IEndpointRegistry endpoints) : OriginKeySourceBase
{
    /// <inheritdoc />
    public override ModelOrigin Origin => ModelOrigin.Endpoint;

    /// <inheritdoc />
    public override Task<ResolveOutcome> ResolveAsync(string step, StepModelChoice choice, CatalogModel model, StepOptions options,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(choice);
        ArgumentNullException.ThrowIfNull(model);
        if (!EndpointCodes.TryId(model.Provider, out var endpointId) || endpoints.Find(endpointId) is not { } endpoint)
        {
            return Task.FromResult(Missing(MissingReason.Unknown, $"The local server of '{choice.Model}' was deleted."));
        }

        return Task.FromResult(Ready(model, new ApiKey { Provider = model.Provider, Label = endpoint.Name, Secret = endpoint.Token }, string.Empty));
    }
}
