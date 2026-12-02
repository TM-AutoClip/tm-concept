using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Pickers;

/// <inheritdoc cref="IStepRowSync" />
public sealed class StepRowSync : StepRowSyncBase
{
    /// <inheritdoc />
    public override bool CanKeep(StepModelRowViewModel shown, StepModelRowViewModel fresh)
    {
        ArgumentNullException.ThrowIfNull(shown);
        ArgumentNullException.ThrowIfNull(fresh);

        // The texts of a card are fixed when it is made: another interface or content language makes a new card.
        return shown.Step.Code == fresh.Step.Code && shown.Title == fresh.Title && shown.Purpose == fresh.Purpose
            && shown.Recommended == fresh.Recommended && shown.RecommendedCodes.SequenceEqual(fresh.RecommendedCodes, StringComparer.Ordinal);
    }

    /// <inheritdoc />
    protected override void Lists(StepModelRowViewModel shown, StepModelRowViewModel fresh)
    {
        Sync(shown.Options, fresh.Options);
        Sync(shown.Engines, fresh.Engines);
        Sync(shown.Voices, fresh.Voices);
        shown.ListTip = fresh.ListTip;
    }

    /// <inheritdoc />
    protected override void Choice(StepModelRowViewModel shown, StepModelRowViewModel fresh)
    {
        // The reasons first: the note written after the load reads them.
        shown.Fallback = fresh.Fallback;
        shown.Unavailable = fresh.Unavailable;
        shown.Selected = Same(shown.Options, fresh.Selected);
        shown.Effort = shown.Efforts.FirstOrDefault(e => e.Value == fresh.Effort?.Value) ?? shown.Efforts.FirstOrDefault();
        shown.Engine = Same(shown.Engines, fresh.Engine);
        shown.Speed = fresh.Speed;
        shown.CanRefreshVoices = fresh.CanRefreshVoices;
        shown.Voice = Same(shown.Voices, fresh.Voice);
        shown.VoiceStatus = fresh.VoiceStatus;
        shown.Saved = fresh.Saved;
    }
}
