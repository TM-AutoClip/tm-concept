namespace TMConcept.Desktop.Reports;

/// <summary>What <see cref="ReportNames"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface IReportNames
{
    /// <summary>The names, or <c>null</c> when the database is not open or could not be read.</summary>
    Task<IReadOnlyCollection<string>?> ListAsync(CancellationToken cancellationToken);
}
