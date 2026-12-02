using TMConcept.Core.Paths;
using TMConcept.Core.Profiles;

namespace TMConcept.Desktop.ProfileForm;

/// <summary>
/// Where the channel photos live (<see cref="IChannelPhotoFiles"/>): the profile name's folder in the library with a <c>channel</c> folder under
/// it, a stored path relative to the library; a subclass reads, copies and deletes the files.
/// </summary>
public abstract class ChannelPhotoFilesBase : IChannelPhotoFiles
{
    /// <summary>The channel photo's folder under the profile's library folder.</summary>
    protected const string PhotoFolder = "channel";

    /// <summary>The library folder.</summary>
    protected abstract string Library { get; }

    /// <inheritdoc />
    public abstract void Check(string file);

    /// <inheritdoc />
    public abstract string? Stored(Profile profile);

    /// <inheritdoc />
    public string? LeftBehind(string? stored, string name)
    {
        if (stored is null)
        {
            return null;
        }

        string file;
        try
        {
            file = LibraryPaths.Resolve(Library, stored);
        }
        catch (InvalidOperationException)
        {
            return null;
        }

        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        return File.Exists(file) && !string.Equals(Path.GetFullPath(Path.GetDirectoryName(file)!), Path.GetFullPath(FolderOf(name)), comparison) ? file : null;
    }

    /// <inheritdoc />
    public abstract Task<string> CopyAsync(string source, Profile profile, ICollection<string> fresh);

    /// <inheritdoc />
    public abstract void DeleteCopies(IEnumerable<string> fresh);

    /// <inheritdoc />
    public abstract Task DeleteOldAsync(string stored, Guid owner);

    /// <summary>The photo folder of a profile named <paramref name="name"/>.</summary>
    protected string FolderOf(string name) => Path.Combine(Library, LibraryPaths.SafeName(name, "profile"), PhotoFolder);
}
