using TMConcept.Core.Models;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Pickers;

/// <summary>
/// The saved form of a step card (<see cref="IStepChoiceCodec"/>): the copy of a saved choice is the same for every form; a subclass writes
/// the choice, its key and its log text.
/// </summary>
public abstract class StepChoiceCodecBase : IStepChoiceCodec
{
    /// <inheritdoc />
    public abstract StepModelChoice? Desired(StepModelRowViewModel row, Guid? profileId);

    /// <inheritdoc />
    public abstract string Key(StepModelRowViewModel row);

    /// <inheritdoc />
    public abstract string Describe(StepModelRowViewModel row);

    /// <inheritdoc />
    public StepModelChoice Clone(StepModelChoice choice)
    {
        ArgumentNullException.ThrowIfNull(choice);
        return new StepModelChoice
        {
            Step = choice.Step,
            ProfileId = choice.ProfileId,
            Provider = choice.Provider,
            Model = choice.Model,
            KeyId = choice.KeyId,
            OptionsJson = choice.OptionsJson,
        };
    }
}
