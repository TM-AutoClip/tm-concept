using System.Collections.Concurrent;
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
/// (Produced → Approved). Each one is saved, written to the activity log and told to the other pages (<see cref="ConceptEvents"/>, with the
/// page that asked as the sender, so that page does not reload its own change). Approving a concept whose scenes fail
/// <see cref="ISceneWarnings"/> (20 Nov 2026) asks first: an approved concept goes to the video. An approval shows first and writes right
/// behind it (0.1.80, B2, the developer: no delayed or periodic write; a failed write puts the concept back with the reason on the page and
/// an Error in the log).
/// </summary>
public sealed class ConceptActions(IConceptStore concepts, ConceptEvents events, IActivityLog activity, IConfirmDialog confirm, AppSession session,
    Localizer text, ISceneWarnings warnings, ILogger<ConceptActions> logger, IStepTimer timer, Diagnostics.IFrameProbe frames)
{
    /// <summary>
    /// Timing step from the click until the approved concept is drawn in "Approved" (0.1.80, Ö1); the write alone is
    /// <c>concepts.approve.write</c>, with the time it waited for another write (Ö2).
    /// </summary>
    public const string ApproveStep = "concepts.approve";

    // How often ListAsync reads at most while approvals start or end.
    private const int ListTries = 3;

    // The approvals whose write has not ended yet (the screen already shows them approved) and a count that moves whenever one starts or
    // ends, so a list read meanwhile is read again (ListAsync).
    private readonly ConcurrentDictionary<Guid, bool> _approving = new();
    private long _approvals;

    /// <summary>The approval writes started so far, done when every one has ended (tests wait for it).</summary>
    internal Task Written { get; private set; } = Task.CompletedTask;

    /// <summary>
    /// The new and the approved concepts of a profile as the screen shows them (0.1.80, B2): an approval whose write has not ended yet is
    /// among the approved ones (a reload that read before its write is not the truth); a list read while an approval started or ended is
    /// read again (a few times at most).
    /// </summary>
    public async Task<(IReadOnlyList<Concept> New, IReadOnlyList<Concept> Approved)> ListAsync(Guid profileId)
    {
        List<Concept> all;
        var tries = 0;
        long seen;
        do
        {
            seen = Interlocked.Read(ref _approvals);
            all = [.. await concepts.ListAsync(profileId, [ConceptStatus.New], false, CancellationToken.None).ConfigureAwait(true),
                .. await concepts.ListAsync(profileId, [ConceptStatus.Approved], false, CancellationToken.None).ConfigureAwait(true)];
        }
        while (seen != Interlocked.Read(ref _approvals) && ++tries < ListTries);

        foreach (var concept in all.Where(c => _approving.ContainsKey(c.Id)))
        {
            concept.Status = ConceptStatus.Approved;
        }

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
        concept.Status = ConceptStatus.Approved;
        _approving[concept.Id] = true;
        Interlocked.Increment(ref _approvals);
        try
        {
            await show().ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Showing it failed before the write started (0.1.80, review): the marker that keeps it approved on every reload goes, the
            // concept is what is saved again and the page says why, as after a failed write.
            logger.LogError(ex, "An approved concept could not be shown; nothing was written and it went back to {Status}", before);
            Ended(concept);
            concept.Status = before;
            restore(before, text.Format("concepts.approve.failed", Title(concept), ex.Message));
            return new ApprovalStart(true, Task.FromResult(false));
        }
        catch (OperationCanceledException)
        {
            Ended(concept);
            concept.Status = before;
            throw;
        }

        var written = WriteApprovalAsync(concept, before, sender, restore);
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

        await concepts.TrashAsync(trashed.Select(c => c.Id).ToList(), reason, CancellationToken.None).ConfigureAwait(true);
        foreach (var concept in trashed)
        {
            concept.Status = ConceptStatus.Trashed;
            activity.Add(ActivityLevel.Info, text.Format("concepts.trashed.done", Title(concept)),
                text.Format("concepts.trashed.done", ActivityPlaceholders.Title));
        }

        logger.LogInformation("{Count} concepts moved to the trash ({Reason})", trashed.Count, reason);
        events.Raise(sender);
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

    private async Task<bool> WriteApprovalAsync(Concept concept, ConceptStatus before, object sender, Action<ConceptStatus, string> restore)
    {
        try
        {
            using (timer.Step("concepts.approve.write", countConnections: true))
            {
                await concepts.SetStatusAsync([concept.Id], ConceptStatus.Approved, CancellationToken.None).ConfigureAwait(true);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // A locked or full disk, a damaged file: the screen goes back to what is saved, the page says why (no dialog, the developer).
            logger.LogError(ex, "The approval of a concept could not be saved; it went back to {Status}", before);
            Ended(concept);
            concept.Status = before;
            restore(before, text.Format("concepts.approve.failed", Title(concept), ex.Message));
            return false;
        }

        Ended(concept);

        activity.Add(ActivityLevel.Info, text.Format("concepts.approved.done", Title(concept)), text.Format("concepts.approved.done", ActivityPlaceholders.Title));
        events.Raise(sender);
        return true;
    }

    private void Ended(Concept concept)
    {
        _approving.TryRemove(concept.Id, out _);
        Interlocked.Increment(ref _approvals);
    }

    private async Task SetAsync(Concept concept, ConceptStatus status, string doneKey, object sender)
    {
        ArgumentNullException.ThrowIfNull(concept);
        await concepts.SetStatusAsync([concept.Id], status, CancellationToken.None).ConfigureAwait(true);
        concept.Status = status;
        activity.Add(ActivityLevel.Info, text.Format(doneKey, Title(concept)), text.Format(doneKey, ActivityPlaceholders.Title));
        events.Raise(sender);
    }

    private static string Title(Concept concept) => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"#{concept.Number} {concept.Title}");
}
