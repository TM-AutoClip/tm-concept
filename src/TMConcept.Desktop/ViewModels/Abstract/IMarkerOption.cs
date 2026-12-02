namespace TMConcept.Desktop.ViewModels;

/// <summary>The read side of <see cref="MarkerOption"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IMarkerOption
{
    /// <summary>See <see cref="MarkerOption.Token"/>.</summary>
    string Token { get; }

    /// <summary>See <see cref="MarkerOption.Hint"/>.</summary>
    string Hint { get; }
}
