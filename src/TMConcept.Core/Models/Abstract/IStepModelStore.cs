using TMConcept.Core.Profiles;

namespace TMConcept.Core.Models;

/// <summary>
/// The models of the pipeline steps, kept per profile and direction (plan 0.1.92, <see cref="ChoiceScope"/>): the last choice made on the
/// page that uses the step (saved when a process starts), shown again the next time. There are no general defaults (since 0.1.6), and a
/// direction never borrows the other one's choices on its own (<see cref="IStepModelCopy"/> copies them when the user asks).
/// </summary>
public interface IStepModelStore
{
    /// <summary>Every saved choice of one profile, in every direction (which installed components a profile uses).</summary>
    Task<IReadOnlyList<StepModelChoice>> ListAllAsync(Guid profileId, CancellationToken cancellationToken);

    /// <summary>Every saved choice of one profile in one direction.</summary>
    Task<IReadOnlyList<StepModelChoice>> ListAsync(ChoiceScope scope, CancellationToken cancellationToken);

    /// <summary>The saved choice of a step in <paramref name="scope"/>; <c>null</c> when none was made yet.</summary>
    Task<StepModelChoice?> GetAsync(string step, ChoiceScope scope, CancellationToken cancellationToken);

    /// <summary>Saves under the choice's profile and direction (<see cref="StepModelChoice.ProfileId"/> is required).</summary>
    Task SaveAsync(StepModelChoice choice, CancellationToken cancellationToken);

    /// <summary>Forgets a step's choice in <paramref name="scope"/> (the other direction keeps its own).</summary>
    Task ClearAsync(string step, ChoiceScope scope, CancellationToken cancellationToken);
}
