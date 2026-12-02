namespace TMConcept.Core.Models;

/// <summary>The result of resolving a step's model (<see cref="ResolveOutcome"/>): the model with its key, or why there is none.</summary>
public interface IResolveOutcome
{
    /// <summary>The chosen model and the key to call it with; null when it is not ready (<see cref="Missing"/> says why).</summary>
    ResolvedModel? Model { get; }

    /// <summary>What is missing; <see cref="MissingReason.None"/> when <see cref="Model"/> is set.</summary>
    MissingReason Missing { get; }

    /// <summary>The English message for the log and the error (names the step's choice, never a key).</summary>
    string Detail { get; }

    /// <summary>Whether the model is ready.</summary>
    bool Ready { get; }
}
