using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.Concepts;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Concepts;

/// <summary>
/// The edit call's failures (<see cref="IConceptAiEditCall"/>), said the same way whatever step failed: no ready model (red, no activity line:
/// the picker shows it), a cancel before anything was sent (nothing was paid), anything else (a locked database, an unexpected answer: red,
/// the concept did not change); a subclass estimates and calls.
/// </summary>
public abstract class ConceptAiEditCallBase(IActivityLog activity, IAppText text, ILogger logger) : IConceptAiEditCall
{
    /// <summary>The interface texts.</summary>
    protected IAppText Text { get; } = text;

    /// <summary>The activity panel.</summary>
    protected IActivityLog Activity { get; } = activity;

    /// <inheritdoc />
    public abstract string? Refusal(Profile? profile, string instruction, StepPickerViewModel picker);

    /// <inheritdoc />
    public abstract Task<string> EstimateAsync(Profile profile, Concept concept, string instruction, StepPickerViewModel picker);

    /// <inheritdoc />
    public async Task<(ParsedConcept? Edited, string Line, bool Failed)> RunAsync(Profile profile, Concept concept, string title, string instruction,
        StepPickerViewModel picker, CallStatusViewModel call, Func<bool> stillOpen, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(stillOpen);
        try
        {
            return await CallAsync(profile, concept, title, instruction, picker, call, stillOpen, cancellationToken).ConfigureAwait(true);
        }
        catch (ModelNotReadyException ex)
        {
            logger.LogWarning("AI edit not started: the {Step} step has no {Missing}", ex.Step, ex.MissingName);
            return (null, Text["concepts.no_model"], true);
        }
        catch (OperationCanceledException)
        {
            // Canceled before anything was sent: nothing was paid.
            var canceled = Text.Format("concepts.ai.canceled", Text.Usd(0));
            Activity.Add(ActivityLevel.Warning, canceled);
            return (null, canceled, false);
        }
        catch (Exception ex)
        {
            // A locked database or an unexpected answer: the box stays open with the reason; the concept did not change.
            logger.LogError(ex, "AI edit failed");
            var failed = Text.Format("error.generic", ex.Message);
            Activity.Add(ActivityLevel.Error, failed);
            return (null, failed, true);
        }
    }

    /// <summary>The call itself (see <see cref="IConceptAiEditCall.RunAsync"/>); the failures above are thrown.</summary>
    protected abstract Task<(ParsedConcept? Edited, string Line, bool Failed)> CallAsync(Profile profile, Concept concept, string title, string instruction,
        StepPickerViewModel picker, CallStatusViewModel call, Func<bool> stillOpen, CancellationToken cancellationToken);
}
