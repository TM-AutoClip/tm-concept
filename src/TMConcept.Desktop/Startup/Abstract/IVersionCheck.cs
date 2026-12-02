namespace TMConcept.Desktop.Startup;

/// <summary>What <see cref="VersionCheck"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface IVersionCheck
{
    /// <summary>Checks the version that ran before against <paramref name="current"/> and acts on it.</summary>
    Task RunAsync(string current, CancellationToken cancellationToken);
}
