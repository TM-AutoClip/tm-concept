namespace TMConcept.Core.References;

/// <summary>The read side of <see cref="ReferenceProgress"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IReferenceProgress
{
    /// <summary>See <see cref="ReferenceProgress.Stage"/>.</summary>
    string Stage { get; }

    /// <summary>See <see cref="ReferenceProgress.Fraction"/>.</summary>
    double Fraction { get; }
}
