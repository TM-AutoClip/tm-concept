namespace TMConcept.Core.Concepts;

/// <summary>The one <see cref="IConceptWriteNotice"/> of a database (<c>ConceptDatabase.ConceptWrites</c>).</summary>
public sealed class ConceptWriteNotice : IConceptWriteNotice
{
    /// <inheritdoc />
    public event EventHandler<IReadOnlyList<Concept>>? Added;

    /// <inheritdoc />
    public event EventHandler<ConceptStatusWrite>? StatusWritten;

    /// <inheritdoc />
    public event EventHandler<ConceptTextWrite>? TextWritten;

    /// <inheritdoc />
    public event EventHandler<IReadOnlyCollection<Guid>>? Deleted;

    /// <inheritdoc />
    public event EventHandler<Guid>? ProfileDeleted;

    /// <inheritdoc />
    public void WroteAdded(IReadOnlyList<Concept> concepts) => Added?.Invoke(this, concepts);

    /// <inheritdoc />
    public void WroteStatus(ConceptStatusWrite write) => StatusWritten?.Invoke(this, write);

    /// <inheritdoc />
    public void WroteText(ConceptTextWrite write) => TextWritten?.Invoke(this, write);

    /// <inheritdoc />
    public void WroteDeleted(IReadOnlyCollection<Guid> ids) => Deleted?.Invoke(this, ids);

    /// <inheritdoc />
    public void WroteProfileDeleted(Guid profileId) => ProfileDeleted?.Invoke(this, profileId);
}
