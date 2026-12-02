namespace TMConcept.Core.Interest;

/// <summary>The read side of <see cref="InterestTheme"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IInterestTheme
{
    /// <summary>See <see cref="InterestTheme.Label"/>.</summary>
    string Label { get; }

    /// <summary>See <see cref="InterestTheme.Percent"/>.</summary>
    int Percent { get; }

    /// <summary>See <see cref="InterestTheme.Example"/>.</summary>
    string Example { get; }
}
