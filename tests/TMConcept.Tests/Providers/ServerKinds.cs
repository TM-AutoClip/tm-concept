using TMConcept.Core.Endpoints;
using TMConcept.Providers.Endpoints;

namespace TMConcept.Tests.Providers;

/// <summary>The local server kinds as the container registers them (ProviderServices, 0.1.83).</summary>
internal static class ServerKinds
{
    /// <summary>One of each kind.</summary>
    public static IReadOnlyList<ILocalServerKind> All { get; } = [new GenericServerKind(), new OllamaServerKind(), new LmStudioServerKind()];

    /// <summary>The kind class of <paramref name="kind"/>.</summary>
    public static ILocalServerKind Of(EndpointKind kind) => All.Single(k => k.Kind == kind);
}
