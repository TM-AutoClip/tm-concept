using TMConcept.Core.References;

namespace TMConcept.Core.Channels;

/// <summary>
/// Puts the measured samples of a channel together into one tempo profile (code layout 2: a service from DI; was a static class).
/// </summary>
public interface ITempoProfileMerger
{
    /// <summary>The merged profile of <paramref name="profiles"/> (at least one), named <paramref name="source"/>.</summary>
    ReferenceTempoProfile Merge(IReadOnlyList<ReferenceTempoProfile> profiles, string source, DateTimeOffset now);

    /// <summary>The median of <paramref name="values"/> (the mean of the middle two for an even count; 0 for none).</summary>
    double Median(IEnumerable<double> values);
}
