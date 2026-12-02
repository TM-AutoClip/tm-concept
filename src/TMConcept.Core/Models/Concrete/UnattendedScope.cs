namespace TMConcept.Core.Models;

/// <summary>Puts the flow's scope back to what it was before <see cref="IMemoryShortfallScope.Begin"/>.</summary>
public sealed class UnattendedScope(AsyncLocal<Func<bool>?> current, Func<bool>? before) : IUnattendedScope
{
    /// <inheritdoc />
    public void Dispose() => current.Value = before;
}
