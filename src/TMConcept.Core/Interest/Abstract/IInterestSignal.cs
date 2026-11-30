namespace TMConcept.Core.Interest;

/// <summary>
/// One kind of evidence of what a channel's user wants (release 3, report "concept-konu-istem-yatay" §3: "every signal its own class, the
/// weights in one place"): a written concept, a made video, a 👍, a 👎, a trash reason. Registered in DI; a new signal is a new class, the
/// profiler sums whatever is registered.
/// </summary>
public interface IInterestSignal
{
    /// <summary>The evidence this signal reads from <paramref name="item"/> with <paramref name="settings"/>' weight (none = it does not apply).</summary>
    IEnumerable<InterestEvidence> Read(InterestItem item, InterestSettings settings);
}
