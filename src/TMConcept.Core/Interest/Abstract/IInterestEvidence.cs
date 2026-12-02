namespace TMConcept.Core.Interest;

/// <summary>The read side of <see cref="InterestEvidence"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IInterestEvidence
{
    /// <summary>See <see cref="InterestEvidence.Item"/>.</summary>
    InterestItem Item { get; }

    /// <summary>See <see cref="InterestEvidence.Axis"/>.</summary>
    InterestAxis Axis { get; }

    /// <summary>See <see cref="InterestEvidence.Weight"/>.</summary>
    double Weight { get; }

    /// <summary>See <see cref="InterestEvidence.At"/>.</summary>
    DateTimeOffset At { get; }
}
