namespace TMConcept.Core.Interest;

/// <summary>
/// The common part of the signals: a signal says on which axis it counts, which weight of <see cref="InterestSettings"/> it takes and when it
/// happened to an item (null = it did not); a style signal needs a known concept type.
/// </summary>
public abstract class InterestSignalBase : IInterestSignal
{
    /// <summary>The axis it counts on.</summary>
    protected abstract InterestAxis Axis { get; }

    /// <summary>Its weight.</summary>
    protected abstract double Weight(InterestSettings settings);

    /// <summary>When it happened to <paramref name="item"/>; null = it did not.</summary>
    protected abstract DateTimeOffset? When(InterestItem item);

    /// <summary>The part of the weight <paramref name="item"/> counts (1 = all of it).</summary>
    protected virtual double Share(InterestItem item) => 1;

    /// <summary>Whether it needs the item's concept type (a style signal: an item of unknown type says nothing about the telling).</summary>
    protected virtual bool NeedsType => false;

    /// <inheritdoc />
    public IEnumerable<InterestEvidence> Read(InterestItem item, InterestSettings settings)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(settings);
        var weight = Weight(settings) * Share(item);
        if (When(item) is not { } at || weight == 0 || (NeedsType && item.ConceptType.Length == 0))
        {
            yield break;
        }

        yield return new InterestEvidence(item, Axis, weight, at);
    }
}
