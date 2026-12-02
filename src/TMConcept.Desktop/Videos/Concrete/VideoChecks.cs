using Microsoft.Extensions.Logging;
using TMConcept.Core.Models;
using TMConcept.Core.Music;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Core.Pronunciation;
using TMConcept.Core.Styles;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Startup;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Videos;

/// <inheritdoc cref="IVideoChecks" />
public sealed class VideoChecks(ProductionChecklistViewModel checklist, IVideoSettingsProvider settings, ICurrentProfile session, IVideoStepSet steps,
    IStepModelResolver resolver, IMusicSourceCatalog musicSources, IMusicFileCheck musicFiles, IPronunciationService pronunciations, IAppText text,
    ILogger<VideoChecks> logger, Core.Videos.IQualityRules qualityRules) : VideoChecksBase(checklist, logger)
{
    /// <inheritdoc />
    public override string? MissingChoice(IModelChoices models)
    {
        ArgumentNullException.ThrowIfNull(models);
        if (settings.Preview().Problem == VideoSettingsProblem.None)
        {
            return null;
        }

        return models.Model(PipelineSteps.VideoCode) is null ? text["video.style.both"] : text["video.style.none"];
    }

    /// <inheritdoc />
    protected override async Task<ChecklistFacts> FactsAsync(IModelChoices models)
    {
        var style = settings.Preview().Settings;
        var language = session.Profile?.ContentLanguage ?? ContentLanguages.English;
        var chosen = steps.Run.Select(models.Model).OfType<CatalogModel>().ToList();
        var withoutKey = await resolver.ProvidersWithoutKeyAsync(chosen, CancellationToken.None).ConfigureAwait(true);
        var ownMusic = style?.Music is { } chosenMusic && musicSources.Find(chosenMusic.Source) is { UserFile: true };
        var file = style?.Music.File ?? string.Empty;

        // ffprobe once per file and change (0.1.82, B5), off the window's thread.
        var (exists, readable) = ownMusic && file.Length > 0 ? await musicFiles.CheckAsync(file, CancellationToken.None).ConfigureAwait(true) : (false, null);

        var voice = models.Model(PipelineSteps.Speech) is not null;

        // The built-in words and the user's own, together (code layout 3: the pronunciation service gives both).
        var dictionaryEmpty = voice && (await pronunciations.RulesAsync(language, CancellationToken.None).ConfigureAwait(true)).Count == 0;
        return new ChecklistFacts
        {
            Template = style is not null,
            CodeModel = models.Model(PipelineSteps.VideoCode) is not null,
            ProvidersWithoutKey = withoutKey,
            Voice = voice,
            OwnMusic = ownMusic, MusicExists = exists, MusicReadable = readable,
            PronunciationEmpty = dictionaryEmpty,
            QualityWithoutReviewer = qualityRules.Reviews(style) && models.Model(PipelineSteps.QualityCheck) is null,
        };
    }
}
