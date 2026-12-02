using TMConcept.Core.Concepts;

namespace TMConcept.Desktop.Concepts;

/// <summary>What <see cref="ConceptActions"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface IConceptActions
{
    /// <summary>The new and the approved concepts of a profile as the screen shows them: from the board (an approval being written is approved).</summary>
    Task<(IReadOnlyList<Concept> New, IReadOnlyList<Concept> Approved)> ListAsync(Guid profileId);

    /// <summary>
    /// Approves a new concept. The question about incomplete scenes comes first (declined: <see cref="ApprovalStart.Declined"/>, nothing
    /// changes). Then <paramref name="show"/> puts it among the approved ones on screen, and the write starts at once in the background
    /// (<see cref="ApprovalStart.Written"/>); when it fails, <paramref name="restore"/> gets the status it had and the line the page shows.
    /// </summary>
    Task<ApprovalStart> ApproveAsync(Concept concept, object sender, Func<Task> show, Action<ConceptStatus, string> restore);

    /// <summary>Takes an approved concept back to the new ones.</summary>
    Task UnapproveAsync(Concept concept, object sender);

    /// <summary>
    /// Moves concepts to the trash with <paramref name="reason"/> (a disliked topic or telling keeps the next prompts away from it; the
    /// duplicate check still counts a trashed concept).
    /// </summary>
    Task TrashAsync(IReadOnlyList<Concept> trashed, TrashReason reason, object sender);

    /// <summary>
    /// Puts the concept of a made video back among the approved ones, so it can be fixed and made again. Not done (with the reason's key)
    /// when the concept is gone or already approved or queued.
    /// </summary>
    Task<(bool Ok, string ErrorKey)> ProduceAgainAsync(Guid? conceptId, object sender);
}
