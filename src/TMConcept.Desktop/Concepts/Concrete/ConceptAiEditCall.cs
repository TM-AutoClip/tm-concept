using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.Concepts;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Concepts;

/// <inheritdoc cref="IConceptAiEditCall" />
public sealed class ConceptAiEditCall(IConceptEditor editor, IStepModelResolver resolver, IActivityLog activity, IAppText text, ILogger<ConceptAiEditCall> logger)
    : ConceptAiEditCallBase(activity, text, logger)
{
    /// <inheritdoc />
    public override string? Refusal(Profile? profile, string instruction, StepPickerViewModel picker)
    {
        ArgumentNullException.ThrowIfNull(instruction);
        ArgumentNullException.ThrowIfNull(picker);
        if (profile is null)
        {
            Activity.Add(ActivityLevel.Warning, Text["profile.needed"]);
            return Text["profile.needed"];
        }

        if (instruction.Length == 0)
        {
            return Text["concepts.ai.empty"];
        }

        if (picker.Model(PipelineSteps.Concepts) is null)
        {
            Activity.Add(ActivityLevel.Warning, Text["concepts.no_model"]);
            return Text["concepts.no_model"];
        }

        return null;
    }

    /// <inheritdoc />
    public override async Task<string> EstimateAsync(Profile profile, Concept concept, string instruction, StepPickerViewModel picker)
    {
        ArgumentNullException.ThrowIfNull(picker);
        if (picker.Model(PipelineSteps.Concepts) is not { } model)
        {
            return Text["concepts.estimate.none"];
        }

        var effort = picker.Row(PipelineSteps.Concepts)?.Effort?.Value ?? string.Empty;
        var estimate = await editor.EstimateAsync(profile, concept, instruction, model, effort, CancellationToken.None).ConfigureAwait(true);
        return Text.Format("concepts.ai.estimate", model.Name, Text.Usd(estimate.MinUsd), Text.Usd(estimate.MaxUsd));
    }

    /// <inheritdoc />
    protected override async Task<(ParsedConcept? Edited, string Line, bool Failed)> CallAsync(Profile profile, Concept concept, string title, string instruction,
        StepPickerViewModel picker, CallStatusViewModel call, Func<bool> stillOpen, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(picker);
        ArgumentNullException.ThrowIfNull(call);
        if (!await picker.PrepareAsync([PipelineSteps.Concepts], "install.purpose.concepts", cancellationToken).ConfigureAwait(true))
        {
            var refused = picker.Status.Length > 0 ? picker.Status : Text["install.cancelled"];
            Activity.Add(ActivityLevel.Warning, refused);
            return (null, refused, true);
        }

        cancellationToken.ThrowIfCancellationRequested();
        var model = await resolver.ResolveAsync(PipelineSteps.Concepts, picker.Choice(PipelineSteps.Concepts), CancellationToken.None).ConfigureAwait(true);
        call.Begin(model.Model.Name);
        var result = await editor.EditAsync(profile, concept, instruction, model, new Progress<Core.Chat.ChatProgress>(call.Report), cancellationToken)
            .ConfigureAwait(true);
        var cost = Text.Usd(result.CostUsd);
        if (cancellationToken.IsCancellationRequested || !stillOpen())
        {
            // Canceled, closed or another profile while the answer was coming: it is not opened (the run and its cost are kept).
            return Canceled(cost);
        }

        if (result.Concept is { } edited)
        {
            Activity.Add(ActivityLevel.Info, Text.Format("concepts.ai.done", title, cost));
            return (edited, Text.Format("concepts.ai.ready", cost), false);
        }

        if (result.ErrorCode == "canceled")
        {
            return Canceled(cost);
        }

        var reason = result.ErrorCode == "parse" ? Text["concepts.parse_failed"] : ProviderErrors.Text(Text, result.ErrorCode);
        var failed = Text.Format("concepts.ai.failed", reason, cost);
        Activity.Add(ActivityLevel.Error, failed);
        return (null, failed, true);
    }

    private (ParsedConcept? Edited, string Line, bool Failed) Canceled(string cost)
    {
        var canceled = Text.Format("concepts.ai.canceled", cost);
        Activity.Add(ActivityLevel.Warning, canceled);
        return (null, canceled, false);
    }
}
