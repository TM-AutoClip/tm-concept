namespace TMConcept.Core.Models;

/// <summary>Every terms class of the app (<see cref="IModelTerms"/>, from the container), looked up by a model or a code.</summary>
public interface IModelTermsCatalog
{
    /// <summary>The terms <paramref name="model"/> is under; null when its catalog entry names none.</summary>
    IModelTerms? Of(CatalogModel model);

    /// <summary>Whether the app has a terms class for <paramref name="code"/> (a catalog entry may only name one it knows).</summary>
    bool Knows(string code);
}
