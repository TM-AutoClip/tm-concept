namespace TMConcept.Desktop.Reports;

/// <summary>What <see cref="ProblemReport"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface IProblemReport
{
    /// <summary>Writes the zip and returns its full path.</summary>
    Task<string> CreateAsync(CancellationToken cancellationToken);
}
