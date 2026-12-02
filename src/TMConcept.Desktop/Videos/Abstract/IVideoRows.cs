using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Videos;

/// <summary>What <see cref="VideoRows"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface IVideoRows
{
    /// <summary>Every version of <paramref name="profileId"/>'s videos, newest first; rows in <paramref name="kept"/> are used again.</summary>
    Task<IReadOnlyList<VideoRowViewModel>> ListAsync(Guid profileId, IEnumerable<VideoRowViewModel> kept, CancellationToken cancellationToken);

    /// <summary>The newest version of each of <paramref name="profileId"/>'s videos, newest first, at most <paramref name="max"/>.</summary>
    Task<IReadOnlyList<VideoRowViewModel>> LatestAsync(Guid profileId, IEnumerable<VideoRowViewModel> kept, int max, CancellationToken cancellationToken);
}
