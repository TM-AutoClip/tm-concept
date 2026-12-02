namespace TMConcept.Desktop.Components;

/// <summary>The read side of <see cref="KeyGateOutcome"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IKeyGateOutcome
{
    /// <summary>See <see cref="KeyGateOutcome.MissingProvider"/>.</summary>
    string? MissingProvider { get; }

    /// <summary>See <see cref="KeyGateOutcome.Untested"/>.</summary>
    IReadOnlyList<string> Untested { get; }
}
