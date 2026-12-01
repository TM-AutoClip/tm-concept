using Microsoft.Extensions.Logging;
using TMConcept.Core.DiskSpace;
using TMConcept.Core.Profiles;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Music;

/// <summary>
/// <see cref="IMusicFileUsage"/> over the database: every profile's music choice (<see cref="ProfileChoiceKind.Media"/> in
/// <c>profile_choices</c>) and every made video's frozen settings (<see cref="VideoRecord.SettingsJson"/>), read through their EF stores.
/// </summary>
public sealed class MusicFileUsage(IMusicLibrary library, IProfileChoiceRows choices, IVideoStore videos, IFolderDiscard discard, ILogger<MusicFileUsage> logger)
    : MusicFileUsageBase(discard, logger)
{
    /// <inheritdoc />
    protected override string Folder => library.PickedFolder;

    /// <inheritdoc />
    protected override async Task<IReadOnlyList<(string Name, string Json)>> StoredDocumentsAsync(CancellationToken cancellationToken)
    {
        var media = await choices.AllAsync(ProfileChoiceKind.Media, cancellationToken).ConfigureAwait(false);
        var made = await videos.AllAsync(cancellationToken).ConfigureAwait(false);
        return media.Select(m => ("The music choice of profile " + m.ProfileId.ToString("N"), m.Json))
            .Concat(made.Select(v => ("The settings of video " + v.Id.ToString("N"), v.SettingsJson)))
            .ToList();
    }
}
