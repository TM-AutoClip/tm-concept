namespace TMConcept.Core.Interest;

/// <summary>
/// <see cref="IInterestSettingsProvider"/>: the defaults of <see cref="InterestSettings"/> (no screen changes them yet; a later setting is a
/// change of this class only, the signals and the profiler read the provider).
/// </summary>
public sealed class InterestSettingsProvider : IInterestSettingsProvider
{
    private static readonly InterestSettings Defaults = new();

    /// <inheritdoc />
    public InterestSettings Current => Defaults;
}
