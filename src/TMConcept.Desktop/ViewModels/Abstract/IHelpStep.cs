namespace TMConcept.Desktop.ViewModels;

/// <summary>The read side of <see cref="HelpStep"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IHelpStep
{
    /// <summary>See <see cref="HelpStep.Number"/>.</summary>
    int Number { get; }

    /// <summary>See <see cref="HelpStep.Text"/>.</summary>
    string Text { get; }

    /// <summary>See <see cref="HelpStep.Link"/>.</summary>
    Uri? Link { get; }

    /// <summary>See <see cref="HelpStep.HasLink"/>.</summary>
    bool HasLink { get; }
}
