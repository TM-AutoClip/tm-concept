namespace TMConcept.Desktop.Components;

/// <summary>The read side of <see cref="ModelStartOutcome"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IModelStartOutcome
{
    /// <summary>See <see cref="ModelStartOutcome.Ready"/>.</summary>
    bool Ready { get; }

    /// <summary>See <see cref="ModelStartOutcome.Reason"/>.</summary>
    string Reason { get; }
}
