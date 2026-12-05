using TMConcept.Core.Profiles;

namespace TMConcept.Core.Models;

/// <summary>
/// "Öbür yöndekileri kopyala" (plan 0.1.92): fills the steps of a direction that have no choice yet with the profile's choices of the other
/// direction. A step that has a choice (an explicit "off" too) is never overwritten, and nothing is chosen that the user did not choose in
/// the other direction (no default model).
/// </summary>
public interface IStepModelCopy
{
    /// <summary>Copies into <paramref name="to"/> every step it has no choice for; the number of steps copied.</summary>
    Task<int> CopyMissingAsync(ChoiceScope to, CancellationToken cancellationToken);

    /// <summary>
    /// A new choice with the step, model, key and options of <paramref name="choice"/>, kept for <paramref name="profileId"/> in
    /// <paramref name="format"/> (plan 0.1.92 review: the one place that copies a choice, so a field added later is copied everywhere; the
    /// step picker's clone uses it too).
    /// </summary>
    StepModelChoice CopyOf(IStepModelChoice choice, Guid? profileId, VideoFormat format);
}
