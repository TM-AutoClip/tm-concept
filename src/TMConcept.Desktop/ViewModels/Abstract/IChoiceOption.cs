namespace TMConcept.Desktop.ViewModels;

/// <summary>The read side of <see cref="ChoiceOption"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IChoiceOption
{
    /// <summary>See <see cref="ChoiceOption.Value"/>.</summary>
    string Value { get; }

    /// <summary>See <see cref="ChoiceOption.Label"/>.</summary>
    string Label { get; }
}
