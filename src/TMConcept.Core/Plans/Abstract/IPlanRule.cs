namespace TMConcept.Core.Plans;

/// <summary>
/// One rule of the app's scene plan that the code enforces (F2, 0.1.41): the prompt asks for it, the model may miss it, the code finds it.
/// <see cref="IPlanReader.Problems(IReadOnlyList{PlanItem}, PlanCheck)"/> applies every rule from DI by its <see cref="Order"/> (S6 of the
/// code layout report, B20; before, a static list in the reader); what they find joins the plan's single repair request (no extra call).
/// Findings are in English, for the log and the repair request. A new rule is a new class and a DI registration.
/// </summary>
public interface IPlanRule
{
    /// <summary>Where the rule's findings stand among the others (lower first).</summary>
    int Order { get; }

    /// <summary>What <paramref name="items"/> (the answer as read, before cleaning) break of this rule (empty = kept).</summary>
    IEnumerable<string> Problems(IReadOnlyList<PlanItem> items, PlanCheck check);
}
