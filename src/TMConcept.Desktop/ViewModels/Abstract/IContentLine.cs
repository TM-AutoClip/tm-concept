namespace TMConcept.Desktop.ViewModels;

/// <summary>The read side of <see cref="ContentLine"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IContentLine
{
    /// <summary>See <see cref="ContentLine.Text"/>.</summary>
    string Text { get; }

    /// <summary>See <see cref="ContentLine.IsScene"/>.</summary>
    bool IsScene { get; }
}
