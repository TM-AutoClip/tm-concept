using System.Globalization;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Pickers;

/// <inheritdoc cref="IStepChoiceCodec" />
public sealed class StepChoiceCodec(IStepModelCopy copies) : StepChoiceCodecBase(copies)
{
    /// <inheritdoc />
    public override StepModelChoice? Desired(StepModelRowViewModel row, ChoiceScope? scope)
    {
        ArgumentNullException.ThrowIfNull(row);
        var options = new StepOptions
        {
            Effort = row.Effort?.Value ?? string.Empty,
            Engine = row.Engine?.Kind ?? StepOptions.DefaultEngine,
            Voice = row.Voice?.Value ?? string.Empty,
            Speed = (double)Math.Clamp(row.Speed ?? 1, (decimal)ProfileLimits.SpeedMin, (decimal)ProfileLimits.SpeedMax),
        };
        var choice = new StepModelChoice
        {
            Step = row.Step.Code, ProfileId = scope?.ProfileId, Format = scope?.Format ?? default, OptionsJson = StepModelResolver.OptionsJson(options),
        };
        switch (row.Selected?.Kind)
        {
            case StepOptionKind.Unavailable when row.Selected.Kept is { } kept:
                // Kept exactly as it was saved (model, effort, voice…): never rewritten from what the row shows now.
                return Clone(kept);
            case StepOptionKind.Model:
                choice.Provider = row.Selected.Model!.Provider;
                choice.Model = row.Selected.Model.Id;
                return choice;
            case StepOptionKind.None when row.Step.Optional:
                choice.Provider = ModelProviders.Off;
                return choice;
            case StepOptionKind.None when row.IsEngineStep && options.Engine != StepOptions.DefaultEngine:
                // No code model yet, but an engine other than the default: the engine choice is kept.
                return choice;
            default:
                return null;
        }
    }

    /// <inheritdoc />
    public override string Key(StepModelRowViewModel row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return string.Join('|', row.Selected?.Kind.ToString() ?? string.Empty,
            row.Selected?.Model is { } m ? m.Provider + "/" + m.Id : row.Selected?.Kept is { } kept ? kept.Provider + "/" + kept.Model : string.Empty,
            row.Effort?.Value ?? string.Empty,
            row.IsEngineStep ? row.Engine?.Kind.ToString() ?? string.Empty : string.Empty,
            row.IsVoiceStep ? row.Voice?.Value ?? string.Empty : string.Empty,
            row.IsVoiceStep ? (row.Speed ?? 1).ToString("0.00", CultureInfo.InvariantCulture) : string.Empty);
    }

    /// <inheritdoc />
    public override string Describe(StepModelRowViewModel row)
    {
        ArgumentNullException.ThrowIfNull(row);
        var model = row.Selected switch
        {
            { Kind: StepOptionKind.Unavailable, Kept: { } kept } => kept.Provider + "/" + kept.Model + " (kept, not available now)",
            { Model: { } m } => m.Provider + "/" + m.Id,
            _ => row.Step.Optional ? "nothing (off)" : "no model",
        };

        // The speed of a voice too (0.1.23's log could not tell whether a changed speed was saved); never the voice, which may be the user's own.
        return model + " (effort " + (row.Effort?.Value is { Length: > 0 } effort ? effort : "automatic") + ", engine "
            + (row.IsEngineStep ? row.Engine?.Kind.ToString() ?? "-" : "-")
            + (row.IsVoiceStep ? ", speed " + (row.Speed ?? 1).ToString("0.00", CultureInfo.InvariantCulture) : string.Empty) + ")";
    }
}
