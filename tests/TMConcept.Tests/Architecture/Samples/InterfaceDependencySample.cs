using Microsoft.Extensions.Logging;

namespace TMConcept.Tests.Architecture.Samples;

/// <summary>Not findings: an interface, a list of interfaces, a data row and a logger named after a concrete class.</summary>
public sealed class InterfaceDependencySample(ISampleContract contract, IEnumerable<ISampleContract> all, SampleRow row,
    ILogger<ConcreteServiceSample> logger) : ISampleContract
{
    /// <inheritdoc />
    public int Value => contract.Value + all.Count() + row.Id + (logger.IsEnabled(LogLevel.Debug) ? 1 : 0);
}
