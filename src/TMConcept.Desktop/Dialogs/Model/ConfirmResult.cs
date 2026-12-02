namespace TMConcept.Desktop.Dialogs;

/// <summary>Answer of a confirmation.</summary>
public sealed record ConfirmResult(bool Confirmed, bool Checked) : IConfirmResult;
