using System.Text.Json;

namespace TMConcept.Storage.Keys;

/// <summary>Reads and writes the key file atomically (write to a temporary file, then replace); the envelope is JSON.</summary>
public sealed class KeyFile : KeyFileBase
{
    /// <inheritdoc />
    protected override KeyEnvelope Parse(string text) =>
        JsonSerializer.Deserialize(text, StorageJsonContext.Default.KeyEnvelope) ?? throw new InvalidDataException("The key file is empty or damaged.");

    /// <inheritdoc />
    protected override string Format(KeyEnvelope envelope) => JsonSerializer.Serialize(envelope, StorageJsonContext.Default.KeyEnvelope);
}
