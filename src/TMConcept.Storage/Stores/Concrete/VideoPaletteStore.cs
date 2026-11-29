using System.Text.Json;
using TMConcept.Core.Render;
using TMConcept.Core.Styles;
using TMConcept.Storage.Database;

namespace TMConcept.Storage.Stores;

/// <summary>
/// <see cref="IVideoPaletteStore"/>: one settings document (<c>settings</c> row "video-palettes", a JSON list), so the saved palettes need no
/// schema step and travel with the encrypted database and its backups.
/// </summary>
public sealed class VideoPaletteStore(ConceptDatabase database) : SettingDocumentStoreBase(database), IVideoPaletteStore
{
    private const string Key = SettingKeys.VideoPalettes;

    /// <inheritdoc />
    public async Task<IReadOnlyList<SavedPalette>> ListAsync(CancellationToken cancellationToken)
    {
        return await Database.ReadAsync<IReadOnlyList<SavedPalette>>(async db =>
        {
            return (await ReadAsync(db, cancellationToken).ConfigureAwait(false))
                .OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy(p => p.CreatedAtUtc).ToList();
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SaveAsync(SavedPalette palette, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(palette);
        var name = palette.Name?.Trim() ?? string.Empty;
        if (name.Length == 0 || name.Length > VideoStyleLimits.NameMax)
        {
            throw new ArgumentException("A palette needs a name of 1 to " + VideoStyleLimits.NameMax + " characters.", nameof(palette));
        }

        var check = PaletteDesigner.Check(palette.Colors);
        if (!check.Ok)
        {
            throw new ArgumentException("The palette cannot be saved: " + string.Join(", ", check.Errors) + ".", nameof(palette));
        }

        palette.Name = name;
        palette.Colors = palette.Colors with { Id = VideoPalettes.CustomId };
        await Database.WriteAsync(async db =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            var all = await ReadAsync(db, cancellationToken).ConfigureAwait(false);
            var index = all.FindIndex(p => p.Id == palette.Id);
            if (index >= 0)
            {
                all[index] = palette;
            }
            else
            {
                if (all.Count >= VideoStyleLimits.PalettesMax)
                {
                    throw new VideoStyleLimitException($"There are already {VideoStyleLimits.PalettesMax} saved palettes; delete one first.");
                }

                all.Add(palette);
            }

            await WriteAsync(db, all, cancellationToken).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        await Database.WriteAsync(async db =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            var all = await ReadAsync(db, cancellationToken).ConfigureAwait(false);
            if (all.RemoveAll(p => p.Id == id) > 0)
            {
                await WriteAsync(db, all, cancellationToken).ConfigureAwait(false);
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<List<SavedPalette>> ReadAsync(ConceptDbContext db, CancellationToken cancellationToken)
    {
        var value = await ValueAsync(db, Key, cancellationToken).ConfigureAwait(false);
        return value is null
            ? []
            : JsonSerializer.Deserialize(value, CoreJsonContext.Default.ListSavedPalette)
                ?? throw new InvalidDataException("The saved palettes are stored empty.");
    }

    private static Task WriteAsync(ConceptDbContext db, List<SavedPalette> all, CancellationToken cancellationToken) =>
        WriteAsync(db, Key, all, CoreJsonContext.Default.ListSavedPalette, cancellationToken);
}
