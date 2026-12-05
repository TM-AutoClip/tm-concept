using Microsoft.Extensions.Logging;
using TMConcept.Core.Concepts;
using TMConcept.Core.Models;
using TMConcept.Core.Paths;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Covers;

/// <summary>
/// <see cref="ICoverRemaker"/> (plan 0.1.94): the version's direction's cover models, its concept's title and topic (the video's title when
/// the concept is gone) and the narration kept in its folder (<see cref="VideoFolders.NarrationFile"/>; none when a trim removed it), made
/// and recorded by <see cref="ICoverProduction"/> as the video step does it; a failure keeps the old cover and its state (only what it paid is
/// added) and throws.
/// </summary>
public sealed class CoverRemaker(ICoverProduction covers, IStepModelResolver resolver, IChoiceScopes scopes, IConceptStore concepts, IAppPaths paths,
    ILogger<CoverRemaker> logger) : ICoverRemaker
{
    /// <inheritdoc />
    public async Task<bool> ReadyAsync(IProfile profile, VideoRecord video, CancellationToken cancellationToken) =>
        await ChoicesAsync(profile, video, cancellationToken).ConfigureAwait(false) is not null;

    /// <inheritdoc />
    public async Task<bool> RemakeAsync(IProfile profile, VideoRecord video, IProgress<VideoProgress>? progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(video);
        if (await ChoicesAsync(profile, video, cancellationToken).ConfigureAwait(false) is not { } choices)
        {
            return false;
        }

        var concept = video.ConceptId is { } id ? await concepts.GetAsync(id, cancellationToken).ConfigureAwait(false) : null;
        var narration = await NarrationAsync(LibraryPaths.Resolve(paths.LibraryDirectory, video.Folder), cancellationToken).ConfigureAwait(false);
        var steps = new VideoStepProgress([(VideoStepKind.Cover, 1)], progress);
        await covers.MakeAsync(new CoverOrder(video, choices.Text, choices.Image, concept?.Title ?? video.Title, concept?.Topic ?? string.Empty,
            narration, profile.ContentLanguage, steps, video.CoverPath, video.CoverState), cancellationToken).ConfigureAwait(false);
        logger.LogInformation("The cover of video {Id} was made again", video.Id);
        return true;
    }

    /// <summary>The cover text and cover image choices of the version's direction; null when either is not chosen.</summary>
    private async Task<(StepModelChoice Text, StepModelChoice Image)?> ChoicesAsync(IProfile profile, VideoRecord video, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(video);
        var scope = scopes.Of(profile, video);
        var text = await resolver.ChoiceAsync(PipelineSteps.CoverText, scope, cancellationToken).ConfigureAwait(false);
        var image = await resolver.ChoiceAsync(PipelineSteps.CoverImage, scope, cancellationToken).ConfigureAwait(false);
        return StepModelResolver.IsOff(text) || StepModelResolver.IsOff(image) ? null : (text!, image!);
    }

    /// <summary>The narration the version was made with (empty when its file is gone).</summary>
    private static async Task<string> NarrationAsync(string folder, CancellationToken cancellationToken)
    {
        var file = Path.Combine(folder, VideoFolders.NarrationFile);
        return File.Exists(file) ? await File.ReadAllTextAsync(file, cancellationToken).ConfigureAwait(false) : string.Empty;
    }
}
