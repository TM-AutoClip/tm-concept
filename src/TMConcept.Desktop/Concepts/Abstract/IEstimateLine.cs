namespace TMConcept.Desktop.Concepts;

/// <summary>The read side of <see cref="EstimateLine"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IEstimateLine
{
    /// <summary>See <see cref="EstimateLine.Tiny"/>.</summary>
    string Tiny { get; }

    /// <summary>See <see cref="EstimateLine.Detail"/>.</summary>
    string Detail { get; }
}
