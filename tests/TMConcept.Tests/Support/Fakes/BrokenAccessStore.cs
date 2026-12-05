using TMConcept.Core.Models;

namespace TMConcept.Tests.Fakes;

/// <summary>An <see cref="IModelAccessStore"/> whose marks cannot be written (the database busy or the vault closed).</summary>
internal sealed class BrokenAccessStore : IModelAccessStore
{
    /// <inheritdoc />
    public event EventHandler? Changed
    {
        add { }
        remove { }
    }

    /// <inheritdoc />
    public bool IsGreyed(CatalogModel model) => false;

    /// <inheritdoc />
    public Task<bool> BlocksAsync(Guid keyId, CatalogModel model, CancellationToken cancellationToken) => Task.FromResult(false);

    /// <inheritdoc />
    public Task LoadAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <inheritdoc />
    public Task MarkAsync(CatalogModel model, string apiKey, CancellationToken cancellationToken) =>
        Task.FromException(new InvalidOperationException("The database is locked."));

    /// <inheritdoc />
    public Task ForgetKeyAsync(Guid keyId, CancellationToken cancellationToken) => Task.CompletedTask;
}
