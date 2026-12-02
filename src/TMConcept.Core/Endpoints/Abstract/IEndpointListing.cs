namespace TMConcept.Core.Endpoints;

/// <summary>The read side of <see cref="EndpointListing"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IEndpointListing
{
    /// <summary>See <see cref="EndpointListing.Ok"/>.</summary>
    bool Ok { get; }

    /// <summary>See <see cref="EndpointListing.Code"/>.</summary>
    string Code { get; }

    /// <summary>See <see cref="EndpointListing.Detail"/>.</summary>
    string Detail { get; }

    /// <summary>See <see cref="EndpointListing.Models"/>.</summary>
    IReadOnlyList<ListedModel> Models { get; }

    /// <summary>See <see cref="EndpointListing.Kind"/>.</summary>
    EndpointKind Kind { get; }

    /// <summary>See <see cref="EndpointListing.Address"/>.</summary>
    string Address { get; }

    /// <summary>See <see cref="EndpointListing.Version"/>.</summary>
    string Version { get; }
}
