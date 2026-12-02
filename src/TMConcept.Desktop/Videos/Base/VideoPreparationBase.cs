using Microsoft.Extensions.Logging;
using TMConcept.Core.Models;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Videos;

/// <summary>
/// The preparation's frame (<see cref="IVideoPreparation"/>): a cancel while preparing is a "not ready", and the reason is the picker's
/// (or "cancelled" when it gave none); a subclass says which steps and components the videos need.
/// </summary>
public abstract class VideoPreparationBase(IAppText text, ILogger logger) : IVideoPreparation
{
    /// <inheritdoc />
    public async Task<string?> PrepareAsync(IModelChoices models, IReadOnlyList<CatalogModel> sectionModels, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(models);
        bool ready;
        try
        {
            // The models the video choices need (the profile's music model, 0.1.55) are made ready with the step models (S3): their licence
            // and an online model's key are asked, their downloads go into the same one confirmation as the others.
            ready = await models.PrepareAsync(Needed(models), "install.purpose.video", cancellationToken, Components, sectionModels).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation("Videos not started: cancelled while preparing");
            ready = false;
        }

        if (ready)
        {
            return null;
        }

        logger.LogWarning("Videos not started: the chosen models are not ready");
        return models.Status.Length > 0 ? models.Status : text["install.cancelled"];
    }

    /// <summary>The components every video needs besides its models (ffmpeg).</summary>
    protected abstract IReadOnlyList<string> Components { get; }

    /// <summary>The steps whose models the videos need with the choices shown now.</summary>
    protected abstract IReadOnlyList<string> Needed(IModelChoices models);
}
