namespace TMConcept.Core.Models;

/// <summary>
/// What <see cref="IStepModelResolver.TryResolveAsync"/> found for a step (code layout 3, 0.1.86): the chosen model and its key, or no model
/// and the reason. Never a substitute: when the chosen model cannot be used, <see cref="Model"/> is null.
/// </summary>
public sealed record ResolveOutcome(ResolvedModel? Model, MissingReason Missing, string Detail) : IResolveOutcome
{
    /// <inheritdoc />
    public bool Ready => Model is not null;
}
