namespace TMConcept.Core.Settings;

/// <summary>The one <see cref="ISettingsWriteNotice"/> of a database (<c>ConceptDatabase.Writes</c>).</summary>
public sealed class SettingsWriteNotice : ISettingsWriteNotice
{
    /// <inheritdoc />
    public event EventHandler? Written;

    /// <inheritdoc />
    public void Wrote(object store)
    {
        ArgumentNullException.ThrowIfNull(store);
        Written?.Invoke(store, EventArgs.Empty);
    }
}
