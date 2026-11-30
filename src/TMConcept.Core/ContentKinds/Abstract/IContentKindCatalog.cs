namespace TMConcept.Core.ContentKinds;

/// <summary>The content kinds from DI (0.1.72): the list the profile offers and the kind of a stored id.</summary>
public interface IContentKindCatalog
{
    /// <summary>Every kind in its order; the first is the one taken from the channel content (<see cref="ContentKindIds.Inferred"/>).</summary>
    IReadOnlyList<IContentKind> All { get; }

    /// <summary>The kind of a stored id; an empty, unknown or removed id reads as the inferred kind (the profile still works).</summary>
    IContentKind Of(string? id);
}
