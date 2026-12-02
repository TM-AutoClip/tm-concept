namespace TMConcept.Desktop.ViewModels;

/// <summary>The read side of <see cref="NumberChoice"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface INumberChoice
{
    /// <summary>See <see cref="NumberChoice.Value"/>.</summary>
    int Value { get; }

    /// <summary>See <see cref="NumberChoice.Label"/>.</summary>
    string Label { get; }
}
