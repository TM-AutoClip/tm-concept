namespace TMConcept.Desktop.DiskSpace;

/// <summary>
/// <see cref="IFileHolders"/> where the system has no way to ask (Linux: a file in use there never stops its delete, so a failed delete
/// comes from the rights, not from a program).
/// </summary>
public sealed class UnknownFileHolders : IFileHolders
{
    /// <inheritdoc />
    public IReadOnlyList<string> Holding(IReadOnlyCollection<string> files) => [];
}
