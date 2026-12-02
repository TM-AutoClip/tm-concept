using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.Concepts;
using TMConcept.Core.Diagnostics;
using TMConcept.Desktop.Dialogs;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Startup;

namespace TMConcept.Desktop.Concepts;

/// <summary>
/// Every status change of a concept the user makes by hand, in one place for every page (0.1.13; the concept page and the produced page
/// had their own copies): approve, take back from approved (Approved → New), move to the trash with a reason, and produce again
/// (Produced → Approved). Each one goes through the concept board (0.1.82, <see cref="IConceptBoard"/>: shown on every page at once, with
/// the page that asked as the sender, and written right behind) and into the activity log. Approving a concept whose scenes fail
/// <see cref="ISceneWarnings"/> (20 Nov 2026) asks first: an approved concept goes to the video. An approval shows first and writes right
/// behind it (0.1.80, B2, the developer: no delayed or periodic write; a failed write puts the concept back with the reason on the page and
/// an Error in the log).
/// </summary>
public sealed class ConceptActions(IConceptStore concepts, IConceptBoard board, IActivityLog activity, IConfirmDialog confirm, ICurrentProfile session,
    IAppText text, ISceneWarnings warnings, ILogger<ConceptActions> logger, IStepTimer timer, Diagnostics.IFrameProbe frames) : IConceptActions
{
    /// <summary>
    /// Timing step from the click until the approved concept is drawn in "Approved" (0.1.80, Ö1); the write alone is
    /// <c>concepts.approve.write</c>, with the time it waited for another write (Ö2).
    /// </summary>
    public const string ApproveStep = "concepts.approve";

    /// <summary>The approval writes started so far, done when every one has ended (tests wait for it).</summary>
    internal Task Written { get; private set; } = Task.CompletedTask;

    /// <summary>The new and the approved concepts of a profile as the screen shows them: from the board (an approval being written is approved).</summary>
    public async Task<(IReadOnlyList<Concept> New, IReadOnlyList<Concept> Approved)> ListAsync(Guid profileId)
    {
        var all = await board.ListAsync(profileId, [ConceptStatus.New, ConceptStatus.Approved], CancellationToken.None).ConfigureAwait(true);
        return (all.Where(c => c.Status == ConceptStatus.New).ToList(), all.Where(c => c.Status == ConceptStatus.Approved).ToList());
    }

    /// <summary>
    /// Approves a new concept. The question about incomplete scenes comes first (declined: <see cref="ApprovalStart.Declined"/>, nothing
    /// changes). Then <paramref name="show"/> puts it among the approved ones on screen, and the write starts at once in the background
    /// (<see cref="ApprovalStart.Written"/>); when it fails, <paramref name="restore"/> gets the status it had and the line the page shows.
    /// </summary>
    public async Task<ApprovalStart> ApproveAsync(Concept concept, object sender, Func<Task> show, Action<ConceptStatus, string> restore)
    {
        ArgumentNullException.ThrowIfNull(concept);
        ArgumentNullException.ThrowIfNull(show);
        ArgumentNullException.ThrowIfNull(restore);
        timer.Begin(ApproveStep);
        if (concept.Content.Length == 0 && await concepts.GetAsync(concept.Id, CancellationToken.None).ConfigureAwait(true) is { } full)
        {
            // Read once for the scene check: the panel that opens the approved concept shows this text instead of reading it again.
            concept.Content = full.Content;
        }

        var missing = warnings.Text(warnings.Problems(concept.Content, concept.Language, session.Profile));
        if (missing.Length > 0)
        {
            var answer = await confirm.AskAsync(text["concepts.scenes.ask.title"], text.Format("concepts.scenes.ask", Title(concept), missing),
                text["concepts.scenes.ask.accept"], danger: false).ConfigureAwait(true);
            if (!answer.Confirmed)
            {
                logger.LogInformation("A concept whose scenes are not complete was not approved");
                return ApprovalStart.Declined;
            }

            logger.LogInformation("A concept whose scenes are not complete was approved anyway");

            // The time the question was open is the user's, not the app's.
            timer.Begin(ApproveStep);
        }

        var before = concept.Status;
        var edit = board.Apply([concept.Id], ConceptStatus.Approved, sender);
        concept.Status = ConceptStatus.Approved;
        try
        {
            await show().ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Showing it failed before the write started (0.1.80, review): the board goes back, the concept is what is saved again and the
            // page says why, as after a failed write.
            logger.LogError(ex, "An approved concept could not be shown; nothing was written and it went back to {Status}", before);
            board.Undo(edit);
            concept.Status = before;
            restore(before, text.Format("concepts.approve.failed", Title(concept), ex.Message));
            return new ApprovalStart(true, Task.FromResult(false));
        }
        catch (OperationCanceledException)
        {
            board.Undo(edit);
            concept.Status = before;
            throw;
        }

        var written = WriteApprovalAsync(concept, before, edit, restore);
        Written = Written.IsCompleted ? written : Task.WhenAll(Written, written);
        await frames.NextFrameAsync().ConfigureAwait(true);
        timer.End(ApproveStep);
        return new ApprovalStart(true, written);
    }

    /// <summary>Takes an approved concept back to the new ones.</summary>
    public Task UnapproveAsync(Concept concept, object sender) => SetAsync(concept, ConceptStatus.New, "concepts.unapproved.done", sender);

    /// <summary>
    /// Moves concepts to the trash with <paramref name="reason"/> (a disliked topic or telling keeps the next prompts away from it; the
    /// duplicate check still counts a trashed concept).
    /// </summary>
    public async Task TrashAsync(IReadOnlyList<Concept> trashed, TrashReason reason, object sender)
    {
        ArgumentNullException.ThrowIfNull(trashed);
        if (trashed.Count == 0)
        {
            return;
        }

        await board.TrashAsync(trashed.Select(c => c.Id).ToList(), reason, sender, CancellationToken.None).ConfigureAwait(true);
        foreach (var concept in trashed)
        {
            concept.Status = ConceptStatus.Trashed;
            activity.Add(ActivityLevel.Info, text.Format("concepts.trashed.done", Title(concept)),
                text.Format("concepts.trashed.done", ActivityPlaceholders.Title));
        }

        logger.LogInformation("{Count} concepts moved to the trash ({Reason})", trashed.Count, reason);
    }

    /// <summary>
    /// Puts the concept of a made video back among the approved ones, so it can be fixed and made again. Not done (with the reason's key)
    /// when the concept is gone or already approved or queued.
    /// </summary>
    public async Task<(bool Ok, string ErrorKey)> ProduceAgainAsync(Guid? conceptId, object sender)
    {
        var concept = conceptId is { } id ? await concepts.GetAsync(id, CancellationToken.None).ConfigureAwait(true) : null;
        if (concept is null)
        {
            return (false, "produced.again.gone");
        }

        if (concept.Status is ConceptStatus.Queued or ConceptStatus.Approved)
        {
            return (false, "produced.again.already");
        }

        await SetAsync(concept, ConceptStatus.Approved, "produced.again.done", sender).ConfigureAwait(true);
        return (true, string.Empty);
    }

    private async Task<bool> WriteApprovalAsync(Concept concept, ConceptStatus before, ConceptEdit edit, Action<ConceptStatus, string> restore)
    {
        try
        {
            using (timer.Step("concepts.approve.write", countConnections: true))
            {
                await board.WriteAsync(edit, CancellationToken.None).ConfigureAwait(true);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // A locked or full disk, a damaged file: the board already went back to what is saved, the page says why (no dialog, the developer).
            logger.LogError(ex, "The approval of a concept could not be saved; it went back to {Status}", before);
            concept.Status = before;
            restore(before, text.Format("concepts.approve.failed", Title(concept), ex.Message));
            return false;
        }

        activity.Add(ActivityLevel.Info, text.Format("concepts.approved.done", Title(concept)), text.Format("concepts.approved.done", ActivityPlaceholders.Title));
        return true;
    }

    private async Task SetAsync(Concept concept, ConceptStatus status, string doneKey, object sender)
    {
        ArgumentNullException.ThrowIfNull(concept);
        await board.SetStatusAsync([concept.Id], status, sender, CancellationToken.None).ConfigureAwait(true);

        // The board changed its own copy; a concept read from the store (produce again) follows too.
        concept.Status = status;
        activity.Add(ActivityLevel.Info, text.Format(doneKey, Title(concept)), text.Format(doneKey, ActivityPlaceholders.Title));
    }

    private static string Title(Concept concept) => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"#{concept.Number} {concept.Title}");
}
