using TMConcept.Core.Styles;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Pipeline;

/// <inheritdoc cref="IVideoStepSet" />
public sealed class VideoStepSet(Videos.IQualityRules qualityRules, Covers.ICoverSwitch cover) : IVideoStepSet
{
    private static readonly IReadOnlyList<string> Optional = [PipelineSteps.Images, PipelineSteps.ImagePoints, PipelineSteps.Speech];

    /// <inheritdoc />
    public IReadOnlyList<string> Page => PipelineSteps.VideoPage;

    /// <inheritdoc />
    public IReadOnlyList<string> Run { get; } = [PipelineSteps.VideoCode, PipelineSteps.Images, PipelineSteps.ImagePoints, PipelineSteps.QualityCheck, PipelineSteps.Speech];

    /// <inheritdoc />
    public IReadOnlyList<string> Version { get; } = [PipelineSteps.VideoCode, PipelineSteps.Speech];

    /// <inheritdoc />
    public IReadOnlyList<string> Required(Func<string, bool> chosen, IProductionSettings? production)
    {
        ArgumentNullException.ThrowIfNull(chosen);
        var needed = new List<string> { PipelineSteps.VideoCode };
        needed.AddRange(Optional.Where(chosen));
        if (qualityRules.Reviews(production) && chosen(PipelineSteps.QualityCheck))
        {
            needed.Add(PipelineSteps.QualityCheck);
        }

        // Plan 0.1.94: the cover's models only with "Kapak da üret" on and both chosen (one without the other makes no cover).
        if (cover.On && chosen(PipelineSteps.CoverText) && chosen(PipelineSteps.CoverImage))
        {
            needed.AddRange([PipelineSteps.CoverText, PipelineSteps.CoverImage]);
        }

        return needed;
    }

    /// <inheritdoc />
    public IReadOnlyList<string> RequiredForVersion(string step, bool chosen) => step == PipelineSteps.Speech && !chosen ? [] : [step];
}
