namespace TMConcept.Core.Diagnostics;

/// <summary>
/// An error the app raises itself (0.1.83, code layout: every exception of ours is bound to this contract). Its message is written to the log
/// and may be shown, so it never carries a secret (keys and tokens are masked before they reach a message). Most derive from
/// <see cref="ConceptException"/>; an error that must stay catchable as a framework exception it always was (an
/// <see cref="InvalidOperationException"/> caught by its callers) keeps that base and takes only this contract, so no catch changes.
/// </summary>
public interface IAppError
{
    /// <summary>What went wrong, for the log (and the screen where the caller shows it).</summary>
    string Message { get; }
}
