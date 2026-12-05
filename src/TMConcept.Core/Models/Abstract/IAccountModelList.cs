namespace TMConcept.Core.Models;

/// <summary>
/// What the model catalog reads of the account model lists (plan 0.1.96): the ids each listing provider gave for the user's key, and a
/// signal when one changed. Only providers whose list was read (or saved before) are in <see cref="Lists"/>.
/// </summary>
public interface IAccountModelList
{
    /// <summary>Raised (on any thread) with the provider code when its list changed.</summary>
    event EventHandler<string>? Changed;

    /// <summary>The ids per provider code, as last read.</summary>
    IReadOnlyDictionary<string, IReadOnlyList<string>> Lists { get; }
}
