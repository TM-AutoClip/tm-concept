using Microsoft.Extensions.Logging;
using TMConcept.Core.Concepts;
using TMConcept.Core.Frames;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Core.Styles;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.Videos;

/// <summary>
/// The app's <see cref="IQueueDirectionCheck"/>: each queued concept's direction is read the way its run reads it
/// (<see cref="IChoiceScopes.Of(IJobShapeSource)"/>), and a direction other than the shown one (<see cref="IChoiceScopes.Selected"/>) is
/// asked what its run asks first: its template (<see cref="IVideoSettingsProvider.ForRunAsync"/>) and its code model choice. The texts are
/// the page's own (<c>video.style.*</c>, <c>video.no_model</c>) under the direction's switch label. With "Kapak da üret" on, the same
/// directions are asked for their cover models too (plan 0.1.94), as a warning only.
/// </summary>
public sealed class QueueDirectionCheck(IProfileStore profiles, IConceptStore concepts, IChoiceScopes scopes, IVideoSettingsProvider settings,
    IStepModelResolver resolver, IFrameShapeCatalog frames, IAppText text, ILogger<QueueDirectionCheck> logger, Core.Covers.ICoverSwitch cover)
    : IQueueDirectionCheck
{
    /// <inheritdoc />
    public async Task<string?> MissingAsync(Guid profileId, IReadOnlyList<IQueueItem> items, CancellationToken cancellationToken)
    {
        foreach (var scope in await OthersAsync(profileId, items, cancellationToken).ConfigureAwait(true))
        {
            if (await MissingInAsync(scope, cancellationToken).ConfigureAwait(true) is { } missing)
            {
                logger.LogWarning("The queue was not started: its {Format} videos have no {Missing}", scope.Format, missing);
                return text.Format("video.queue.direction_missing", Direction(scope), text[missing]);
            }
        }

        return null;
    }

    /// <inheritdoc />
    public async Task<string?> CoverGapAsync(Guid profileId, IReadOnlyList<IQueueItem> items, CancellationToken cancellationToken)
    {
        if (!cover.On)
        {
            return null;
        }

        foreach (var scope in await OthersAsync(profileId, items, cancellationToken).ConfigureAwait(true))
        {
            var lacking = new List<string>();
            foreach (var step in (IReadOnlyList<string>)[PipelineSteps.CoverText, PipelineSteps.CoverImage])
            {
                if (StepModelResolver.IsOff(await resolver.ChoiceAsync(step, scope, cancellationToken).ConfigureAwait(true)))
                {
                    lacking.Add(step);
                }
            }

            if (lacking.Count > 0)
            {
                logger.LogWarning("\"Make the cover too\" is on but the queue's {Format} videos have no {Missing} model; they are made without a cover",
                    scope.Format, string.Join(", ", lacking));
                return text.Format("video.queue.direction_cover", Direction(scope), string.Join(", ", lacking.Select(s => text["steps.short." + s])));
            }
        }

        return null;
    }

    // The directions of the still queued items other than the shown one (each once).
    private async Task<IReadOnlyList<ChoiceScope>> OthersAsync(Guid profileId, IReadOnlyList<IQueueItem> items, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (items.Count == 0 || await profiles.GetAsync(profileId, cancellationToken).ConfigureAwait(true) is not { } profile)
        {
            return [];
        }

        var shown = scopes.Selected(profile);
        var others = new List<ChoiceScope>();
        foreach (var item in items)
        {
            // A concept no longer queued (removed meanwhile) is skipped by the run too.
            if (await concepts.GetAsync(item.ConceptId, cancellationToken).ConfigureAwait(true) is { Status: ConceptStatus.Queued } concept
                && scopes.Of(new JobShapeSource(profile, concept)) is var scope && scope != shown && !others.Contains(scope))
            {
                others.Add(scope);
            }
        }

        return others;
    }

    // The direction's switch label.
    private string Direction(ChoiceScope scope) => text["shape.switch." + frames.Of(scope.Format).Key];

    // The text key of what the direction lacks; null when its template and code model are chosen.
    private async Task<string?> MissingInAsync(ChoiceScope scope, CancellationToken cancellationToken)
    {
        var read = await settings.ForRunAsync(scope, cancellationToken).ConfigureAwait(true);
        var code = !StepModelResolver.IsOff(await resolver.ChoiceAsync(PipelineSteps.VideoCode, scope, cancellationToken).ConfigureAwait(true));
        return (read.Settings is not null, code) switch
        {
            (true, true) => null,
            (true, false) => "video.no_model",
            (false, true) => read.Problem == VideoSettingsProblem.TemplateGone ? "video.style.gone" : "video.style.none",
            (false, false) => "video.style.both",
        };
    }
}
