namespace TMConcept.Core.Models;

/// <summary>The contract of <see cref="AccountModelLibrary"/>: the account model lists, their saved copies and reading them again.</summary>
public interface IAccountModelLibrary : IAccountModelList, Keys.IAccountListLibrary
{
    /// <summary>
    /// Reads the model list of <paramref name="provider"/> with its key (the last that passed its test, else the first) and saves it. Never
    /// throws for a provider failure: the result says why and the list stays as it was.
    /// </summary>
    Task<AccountModelRefresh> RefreshAsync(string provider, CancellationToken cancellationToken);
}
