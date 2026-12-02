namespace TMConcept.Core.Components;

/// <summary>
/// Whether a component's folder holds an install: at least one file that is not an unfinished download (<c>.part</c>). An empty folder
/// (an image model's folder is made before its download starts) or one with only a partial download never counts as installed: 0.1.16
/// counted every existing folder, so a failed 9 GB download was offered again as "installed before" after every new version.
/// </summary>
/// <remarks>
/// 0.1.88: was a static class (a disk check); now an instance bound to <see cref="IComponentFolders"/>, from the container where the caller
/// is a service. <see cref="IComponent.WasInstalled"/>'s default and the tool components' base make their own (an interface default and a base
/// built by component sources take no constructor service); the constants stay here.
/// </remarks>
public sealed class ComponentFolders : IComponentFolders
{
    /// <summary>The extension of an unfinished download.</summary>
    public const string PartExtension = ".part";

    /// <summary>
    /// The folder inside <c>tools</c> where the archives of the installers are downloaded (and kept as <c>.part</c> while unfinished). Nothing
    /// in it is an install: an archive is unpacked into its component's folder.
    /// </summary>
    public const string DownloadsFolder = "downloads";

    /// <summary>Whether <paramref name="folder"/> exists and holds at least one finished file (in any sub folder).</summary>
    public bool HasContent(string folder)
    {
        ArgumentNullException.ThrowIfNull(folder);
        if (!Directory.Exists(folder))
        {
            return false;
        }

        try
        {
            return Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
                .Any(f => !f.EndsWith(PartExtension, StringComparison.OrdinalIgnoreCase));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A folder that cannot be read is something on disk: the update offers it again rather than forgetting it.
            return true;
        }
    }
}
