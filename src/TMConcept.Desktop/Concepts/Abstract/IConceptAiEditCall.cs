using TMConcept.Core.Concepts;
using TMConcept.Core.Profiles;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Concepts;

/// <summary>
/// The AI edit of a concept (0.1.15; big classes 2: a part of <see cref="ConceptDetailViewModel"/>): its estimate with the concept model the
/// host page's picker has chosen, and the ONE call with that model and effort (made ready like for a run: key, saved for the profile). What it
/// says goes to the activity panel too; the caller keeps the box, the editor and the running call's line.
/// </summary>
public interface IConceptAiEditCall
{
    /// <summary>
    /// Why the edit cannot be sent now (in red under the box): no profile, an empty wish, no concept
    /// model chosen; null when it can. The missing profile and model are also said in the activity panel.
    /// </summary>
    string? Refusal(Profile? profile, string instruction, StepPickerViewModel picker);

    /// <summary>The estimate of one edit of <paramref name="concept"/> ("Claude Haiku 5.5 · ≈ 0.01 $–0.02 $"), or why there is none.</summary>
    Task<string> EstimateAsync(Profile profile, Concept concept, string instruction, StepPickerViewModel picker);

    /// <summary>
    /// Sends the edit: the edited concept with the line that its result is ready (with its cost), or no concept with the line that says why
    /// (a refused start, a cut or failed answer, a cancel, what it cost) and whether that line is a failure (red; a cancel is not).
    /// <paramref name="stillOpen"/> says, once the answer is there, whether the box that asked still waits for it (not the case after
    /// another profile, another concept or a closed box: the answer is not opened, its run and cost are kept).
    /// </summary>
    Task<(ParsedConcept? Edited, string Line, bool Failed)> RunAsync(Profile profile, Concept concept, string title, string instruction, StepPickerViewModel picker,
        CallStatusViewModel call, Func<bool> stillOpen, CancellationToken cancellationToken);
}
