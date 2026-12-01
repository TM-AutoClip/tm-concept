namespace TMConcept.Tests.Architecture.Samples;

/// <summary>
/// Two public constructors, one filling the service with a stand-in (<see cref="TimeProvider.System"/>): the container would quietly take the
/// shorter one when the registration is missing (PdfExtractor's parameterless constructor, 0.1.78 review).
/// </summary>
public sealed class StandInConstructorSample : ISampleContract
{
    private readonly TimeProvider _time;

    /// <summary>With the system clock.</summary>
    public StandInConstructorSample()
        : this(TimeProvider.System)
    {
    }

    /// <summary>With <paramref name="time"/>.</summary>
    public StandInConstructorSample(TimeProvider time) => _time = time;

    /// <inheritdoc />
    public int Value => _time.GetUtcNow().Second;
}
