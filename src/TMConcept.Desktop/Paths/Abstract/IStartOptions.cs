namespace TMConcept.Desktop.Paths;

/// <summary>The read side of <see cref="StartOptions"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IStartOptions
{
    /// <summary>See <see cref="StartOptions.DataDirectory"/>.</summary>
    string? DataDirectory { get; }

    /// <summary>See <see cref="StartOptions.WaitForProcess"/>.</summary>
    int? WaitForProcess { get; }
}
