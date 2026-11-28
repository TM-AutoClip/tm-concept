using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.Logging;

namespace TMConcept.Core.Profiles;

/// <summary>
/// <see cref="IProfileChoiceStore{T}"/> over the profile choice table: the choices differ only in their kind, JSON, default and what makes
/// a read value whole. A value that cannot be read (damaged JSON, an unknown value) is never swallowed silently: it is logged as a warning
/// and the default is used (S1, 28 Nov 2026; before, the step choice row read as empty without a word).
/// </summary>
/// <typeparam name="T">The choice.</typeparam>
public abstract class ProfileChoiceStoreBase<T>(IProfileChoiceRows rows, ILogger logger) : IProfileChoiceStore<T>
    where T : class
{
    /// <summary>The kind the choice is kept under.</summary>
    protected abstract ProfileChoiceKind Kind { get; }

    /// <summary>The source-generated JSON of the choice.</summary>
    protected abstract JsonTypeInfo<T> Json { get; }

    /// <inheritdoc />
    public async Task<T> GetAsync(Guid profileId, CancellationToken cancellationToken)
    {
        var json = await rows.GetAsync(profileId, Kind, cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(json))
        {
            return Empty();
        }

        T? read;
        try
        {
            read = JsonSerializer.Deserialize(json, Json);
        }
        catch (JsonException ex)
        {
            logger.LogWarning("The profile's {Kind} choice could not be read ({Error}); the default is used", Kind, ex.Message);
            return Empty();
        }

        if (read is null || !Valid(read))
        {
            logger.LogWarning("The profile's {Kind} choice holds an unknown value; the default is used", Kind);
            return Empty();
        }

        return Complete(read);
    }

    /// <inheritdoc />
    public Task SaveAsync(Guid profileId, T value, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(value);
        return rows.SaveAsync(profileId, Kind, JsonSerializer.Serialize(value, Json), cancellationToken);
    }

    /// <summary>The choice when nothing usable was saved.</summary>
    protected abstract T Empty();

    /// <summary>Whether a read value can be used (every value known); the default accepts it.</summary>
    protected virtual bool Valid(T value) => true;

    /// <summary>A read, valid value made whole (a missing part filled); the default returns it as it is.</summary>
    protected virtual T Complete(T value) => value;
}
