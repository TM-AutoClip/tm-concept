using Microsoft.Extensions.Logging;
using TMConcept.Core.Frames;
using TMConcept.Core.Profiles;

namespace TMConcept.Core.Models;

/// <summary>
/// The app's <see cref="IStepModelCopy"/>: the other directions are the shapes of <see cref="IFrameShapeCatalog"/> (no branch on the
/// direction), asked in their order; a step found in more than one takes the first one's choice.
/// </summary>
public sealed class StepModelCopy(IStepModelStore steps, IFrameShapeCatalog frames, ILogger<StepModelCopy> logger) : IStepModelCopy
{
    /// <inheritdoc />
    public async Task<int> CopyMissingAsync(ChoiceScope to, CancellationToken cancellationToken)
    {
        var have = (await steps.ListAsync(to, cancellationToken).ConfigureAwait(false)).Select(c => c.Step).ToHashSet(StringComparer.Ordinal);
        var copied = 0;
        foreach (var shape in frames.All.Where(s => s.Format != to.Format))
        {
            foreach (var choice in await steps.ListAsync(to with { Format = shape.Format }, cancellationToken).ConfigureAwait(false))
            {
                if (have.Add(choice.Step))
                {
                    await steps.SaveAsync(CopyOf(choice, to.ProfileId, to.Format), cancellationToken).ConfigureAwait(false);
                    copied++;
                }
            }
        }

        logger.LogInformation("Step models copied into the {Format} direction: {Count} steps that had no choice", to.Format, copied);
        return copied;
    }

    /// <inheritdoc />
    public StepModelChoice CopyOf(IStepModelChoice choice, Guid? profileId, VideoFormat format)
    {
        ArgumentNullException.ThrowIfNull(choice);
        return new StepModelChoice
        {
            Step = choice.Step,
            ProfileId = profileId,
            Format = format,
            Provider = choice.Provider,
            Model = choice.Model,
            KeyId = choice.KeyId,
            OptionsJson = choice.OptionsJson,
        };
    }
}
