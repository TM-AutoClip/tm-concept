namespace TMConcept.Desktop.Startup;

/// <summary>What <see cref="FileDialogs"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface IFileDialogs
{
    /// <summary>Asks for a file to open; <c>null</c> when canceled.</summary>
    Task<string?> OpenAsync(string titleKey, string filterKey, IReadOnlyList<string> patterns);

    /// <summary>Asks for files to open.</summary>
    Task<IReadOnlyList<string>> OpenManyAsync(string titleKey, string filterKey, IReadOnlyList<string> patterns, bool multiple);
}
