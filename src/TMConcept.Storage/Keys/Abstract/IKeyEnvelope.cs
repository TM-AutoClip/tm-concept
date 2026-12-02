namespace TMConcept.Storage.Keys;

/// <summary>The sealed database key as the key file keeps it: the protector that sealed it and its sealed form.</summary>
public interface IKeyEnvelope
{
    /// <summary>The protector's method (<see cref="KeyMethods"/>).</summary>
    string Method { get; }

    /// <summary>The sealed key.</summary>
    string Payload { get; }
}
