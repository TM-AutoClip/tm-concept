namespace TMConcept.Core.Keys;

/// <summary>The read side of <see cref="ApiKey"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IApiKey
{
    /// <summary>Id.</summary>
    Guid Id { get; }

    /// <summary>Provider code.</summary>
    string Provider { get; }

    /// <summary>Label ("personal", "work").</summary>
    string Label { get; }

    /// <summary>The key.</summary>
    string Secret { get; }

    /// <summary>Added (UTC).</summary>
    DateTimeOffset CreatedAtUtc { get; }

    /// <summary>Last successful connection test (UTC).</summary>
    DateTimeOffset? LastOkAtUtc { get; }
}
