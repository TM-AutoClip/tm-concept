using TMConcept.Core.Models;
using TMConcept.Core.Profiles;

namespace TMConcept.Tests.Desktop;

/// <summary>The real step model store, counting how often the choices of a profile are read (a page that reads again shows here).</summary>
internal sealed class CountingStepModelStore(IStepModelStore inner) : IStepModelStore
{
    public int Lists { get; set; }

    public Task<IReadOnlyList<StepModelChoice>> ListAllAsync(Guid profileId, CancellationToken cancellationToken)
    {
        Lists++;
        return inner.ListAllAsync(profileId, cancellationToken);
    }

    public Task<IReadOnlyList<StepModelChoice>> ListAsync(ChoiceScope scope, CancellationToken cancellationToken)
    {
        Lists++;
        return inner.ListAsync(scope, cancellationToken);
    }

    public Task<StepModelChoice?> GetAsync(string step, ChoiceScope scope, CancellationToken cancellationToken) =>
        inner.GetAsync(step, scope, cancellationToken);

    public Task SaveAsync(StepModelChoice choice, CancellationToken cancellationToken) => inner.SaveAsync(choice, cancellationToken);

    public Task ClearAsync(string step, ChoiceScope scope, CancellationToken cancellationToken) => inner.ClearAsync(step, scope, cancellationToken);
}
