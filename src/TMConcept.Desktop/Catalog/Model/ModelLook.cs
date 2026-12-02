namespace TMConcept.Desktop.Catalog;

/// <summary>
/// How a model's entry looks in any model list (S3, B9; <see cref="IModelOptionFactory"/>): the words after its base label (the fit's, then
/// the licence badge) and its one colour — red wins over orange, orange over yellow, yellow over green.
/// </summary>
/// <param name="Note">The words added to the entry's base label.</param>
/// <param name="IsOk">Green.</param>
/// <param name="IsWarning">Yellow (slow, tight, a licence with conditions).</param>
/// <param name="IsCaution">Orange (a non-commercial licence).</param>
/// <param name="IsError">Red (this computer cannot run it).</param>
/// <param name="Fit">The fit verdict it came from.</param>
public sealed record ModelLook(string Note, bool IsOk, bool IsWarning, bool IsCaution, bool IsError, ModelFitResult Fit) : IModelLook;
