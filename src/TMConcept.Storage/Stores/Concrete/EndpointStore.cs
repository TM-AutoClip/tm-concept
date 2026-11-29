using TMConcept.Core.Endpoints;
using TMConcept.Storage.Database;

namespace TMConcept.Storage.Stores;

/// <summary>
/// <see cref="IEndpointStore"/> in the settings table (no table of its own, so no schema change): the endpoints as one JSON list under
/// <see cref="EndpointsSetting"/> (without tokens), their tokens apart under <see cref="TokensSetting"/> (endpoint id → token). A backup
/// holds the list with the settings and the tokens only when the API keys are ticked (<see cref="Backup.BackupService"/> removes that row
/// otherwise), so an endpoint restored without keys works again once its token is typed in, and a token never travels in a keyless backup.
/// </summary>
public sealed class EndpointStore(ConceptDatabase database) : SettingDocumentStoreBase(database), IEndpointStore
{
    /// <summary>Settings key of the endpoint list.</summary>
    public const string EndpointsSetting = SettingKeys.Endpoints;

    /// <summary>Settings key of the endpoint tokens.</summary>
    public const string TokensSetting = SettingKeys.EndpointTokens;

    /// <inheritdoc />
    public async Task<IReadOnlyList<LocalEndpoint>> ListAsync(CancellationToken cancellationToken)
    {
        return await Database.ReadAsync<IReadOnlyList<LocalEndpoint>>(async db =>
        {
            var (list, tokens) = await ReadAsync(db, cancellationToken).ConfigureAwait(false);
            foreach (var endpoint in list)
            {
                endpoint.Token = tokens.GetValueOrDefault(Key(endpoint.Id)) ?? string.Empty;
            }

            return list.OrderBy(e => e.CreatedAtUtc).ToList();
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SaveAsync(LocalEndpoint endpoint, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(endpoint);
        await Database.WriteAsync(async db =>
        {
            var (list, tokens) = await ReadAsync(db, cancellationToken).ConfigureAwait(false);
            list.RemoveAll(e => e.Id == endpoint.Id);
            list.Add(endpoint);
            tokens.Remove(Key(endpoint.Id));
            if (endpoint.Token.Length > 0)
            {
                tokens[Key(endpoint.Id)] = endpoint.Token;
            }

            await WriteAsync(db, list, tokens, cancellationToken).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        await Database.WriteAsync(async db =>
        {
            var (list, tokens) = await ReadAsync(db, cancellationToken).ConfigureAwait(false);
            list.RemoveAll(e => e.Id == id);
            tokens.Remove(Key(id));
            await WriteAsync(db, list, tokens, cancellationToken).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
    }

    private static string Key(Guid id) => id.ToString("N", System.Globalization.CultureInfo.InvariantCulture);

    private static async Task<(List<LocalEndpoint> List, Dictionary<string, string> Tokens)> ReadAsync(ConceptDbContext db, CancellationToken cancellationToken)
    {
        var list = await ReadAsync(db, EndpointsSetting, StorageJsonContext.Default.ListLocalEndpoint, cancellationToken).ConfigureAwait(false) ?? [];
        var tokens = await ReadAsync(db, TokensSetting, StorageJsonContext.Default.DictionaryStringString, cancellationToken).ConfigureAwait(false) ?? [];
        return (list, tokens);
    }

    private static async Task WriteAsync(ConceptDbContext db, List<LocalEndpoint> list, Dictionary<string, string> tokens, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        // An empty list (or no token) leaves no row, as before.
        if (list.Count > 0)
        {
            await WriteAsync(db, EndpointsSetting, list, StorageJsonContext.Default.ListLocalEndpoint, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            await DeleteAsync(db, EndpointsSetting, cancellationToken).ConfigureAwait(false);
        }

        if (tokens.Count > 0)
        {
            await WriteAsync(db, TokensSetting, tokens, StorageJsonContext.Default.DictionaryStringString, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            await DeleteAsync(db, TokensSetting, cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }
}
