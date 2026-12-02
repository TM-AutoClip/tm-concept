using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.Paths;
using TMConcept.Core.Profiles;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.ProfileForm;

/// <inheritdoc cref="IChannelPhotoFiles" />
public sealed class ChannelPhotoFiles(IAppPaths paths, IProfileStore profiles, Core.Deletion.ILibraryPruner pruner, IActivityLog activity, IAppText text,
    ILogger<ChannelPhotoFiles> logger) : ChannelPhotoFilesBase
{
    /// <inheritdoc />
    protected override string Library => paths.LibraryDirectory;

    /// <inheritdoc />
    public override void Check(string file)
    {
        using var bitmap = new Avalonia.Media.Imaging.Bitmap(file);
    }

    /// <inheritdoc />
    public override string? Stored(Profile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (profile.ChannelPhoto is not { } stored)
        {
            return null;
        }

        try
        {
            return LibraryPaths.Resolve(Library, stored);
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "The channel photo record points outside the library folder; not shown");
            return null;
        }
    }

    /// <inheritdoc />
    public override async Task<string> CopyAsync(string source, Profile profile, ICollection<string> fresh)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(fresh);
        var bytes = await File.ReadAllBytesAsync(source).ConfigureAwait(true);
        var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
        var directory = FolderOf(profile.Name);
        Directory.CreateDirectory(directory);
        var name = profile.Id.ToString("N") + "-" + hash[..10] + "." + LibraryPaths.SafeName(Path.GetExtension(source).TrimStart('.').ToLowerInvariant(), "png");
        var target = Path.Combine(directory, name);
        if (!File.Exists(target))
        {
            await File.WriteAllBytesAsync(target, bytes).ConfigureAwait(true);
            fresh.Add(target);
        }

        return LibraryPaths.Relative(Library, target);
    }

    /// <inheritdoc />
    public override void DeleteCopies(IEnumerable<string> fresh)
    {
        ArgumentNullException.ThrowIfNull(fresh);
        foreach (var file in fresh)
        {
            try
            {
                File.Delete(file);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(ex, "A copy made by a failed profile save could not be deleted");
            }
        }
    }

    /// <inheritdoc />
    public override async Task DeleteOldAsync(string stored, Guid owner)
    {
        try
        {
            if ((await profiles.ListAsync(CancellationToken.None).ConfigureAwait(true)).Any(p => p.Id != owner && p.ChannelPhoto == stored))
            {
                logger.LogInformation("The old channel photo copy is kept: another profile uses it");
                return;
            }

            var file = LibraryPaths.Resolve(Library, stored);
            if (File.Exists(file))
            {
                File.Delete(file);
            }

            // 0.1.76 (plan L9): the photo folder it emptied (a renamed profile's old one) and an emptied profile folder above it go too.
            pruner.Prune([file], Library);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "The old channel photo copy could not be deleted");
            activity.Add(ActivityLevel.Warning, text.Format("profile.photo.delete_failed", ex.Message));
        }
    }
}
