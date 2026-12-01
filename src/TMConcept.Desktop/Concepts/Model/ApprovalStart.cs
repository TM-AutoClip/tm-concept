namespace TMConcept.Desktop.Concepts;

/// <summary>
/// How an approval started (0.1.80, B2): <paramref name="Approved"/> is false when the user did not want a concept with incomplete scenes
/// approved (nothing changed); otherwise the page already shows it approved and <paramref name="Written"/> is the write running behind it
/// (true when saved; false when it failed and the concept went back, the page saying why). <paramref name="Written"/> never throws.
/// </summary>
public readonly record struct ApprovalStart(bool Approved, Task<bool> Written)
{
    /// <summary>Not approved: the user kept the concept as it was.</summary>
    public static ApprovalStart Declined { get; } = new(false, Task.FromResult(false));
}
