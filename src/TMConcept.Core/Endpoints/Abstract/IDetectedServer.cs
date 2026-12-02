namespace TMConcept.Core.Endpoints;

/// <summary>The read side of <see cref="DetectedServer"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IDetectedServer
{
    /// <summary>See <see cref="DetectedServer.Kind"/>.</summary>
    EndpointKind Kind { get; }

    /// <summary>See <see cref="DetectedServer.Address"/>.</summary>
    string Address { get; }

    /// <summary>See <see cref="DetectedServer.Version"/>.</summary>
    string Version { get; }

    /// <summary>See <see cref="DetectedServer.ModelCount"/>.</summary>
    int ModelCount { get; }
}
