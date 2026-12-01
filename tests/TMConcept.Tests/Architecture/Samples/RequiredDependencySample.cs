namespace TMConcept.Tests.Architecture.Samples;

/// <summary>Not findings: a required service, a per-call progress callback and a data value that may be left out.</summary>
public sealed class RequiredDependencySample(ISampleContract contract, IProgress<int>? progress = null, string name = "") : ISampleContract
{
    /// <inheritdoc />
    public int Value => contract.Value + name.Length + (progress is null ? 0 : 1);
}
