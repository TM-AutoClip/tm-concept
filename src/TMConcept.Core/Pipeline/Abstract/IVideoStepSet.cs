using TMConcept.Core.Styles;

namespace TMConcept.Core.Pipeline;

/// <summary>
/// Which model steps a video uses, in one place (S3, 28 Nov 2026, B9 of the code layout report: before, the video page's checklist, its
/// "make ready" and the version editor each wrote their own list, and two of them differed). The video page's picker rows, the steps a video
/// run uses, the ones made ready before videos start, and the version editor's.
/// </summary>
public interface IVideoStepSet
{
    /// <summary>The picker rows of the video page: the video's own steps and the concept step (the AI edit of an approved concept uses it).</summary>
    IReadOnlyList<string> Page { get; }

    /// <summary>The steps a video run uses (the checklist looks at their models): code with its engine, images, image points, quality check, narration.</summary>
    IReadOnlyList<string> Run { get; }

    /// <summary>The picker rows of the version editor (a new version's code and narration).</summary>
    IReadOnlyList<string> Version { get; }

    /// <summary>
    /// The steps made ready before videos start: the code always (a required step); images, image points and narration when a model is chosen
    /// (<paramref name="chosen"/>); the quality check only when the template reviews (<paramref name="production"/>; F11, 0.1.50: a Fast
    /// template never loads it) and a model is chosen; the cover's text and image models only when "Kapak da üret" is on and both are chosen
    /// (plan 0.1.94).
    /// </summary>
    IReadOnlyList<string> Required(Func<string, bool> chosen, IProductionSettings? production);

    /// <summary>The steps made ready before the version editor runs <paramref name="step"/>: none for narration without a voice (a silent version).</summary>
    IReadOnlyList<string> RequiredForVersion(string step, bool chosen);
}
