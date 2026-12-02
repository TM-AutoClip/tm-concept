using Microsoft.Extensions.Logging;
using TMConcept.Core.Media;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Styles;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Videos;

/// <inheritdoc cref="IVideoPreparation" />
public sealed class VideoPreparation(IVideoStepSet steps, IVideoSettingsProvider settings, IMediaTools media, IAppText text, ILogger<VideoPreparation> logger)
    : VideoPreparationBase(text, logger)
{
    /// <inheritdoc />
    protected override IReadOnlyList<string> Components => media.RequiredComponents;

    /// <inheritdoc />
    protected override IReadOnlyList<string> Needed(IModelChoices models) =>
        // The code model always; images, image points, narration when chosen; the quality check only when the template reviews (F11, 0.1.50).
        steps.Required(s => models.Model(s) is not null, settings.Preview().Settings);
}
