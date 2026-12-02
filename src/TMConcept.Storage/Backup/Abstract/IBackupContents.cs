namespace TMConcept.Storage.Backup;

/// <summary>Which parts a backup holds (or a restore brings back).</summary>
public interface IBackupContents
{
    /// <summary>The API keys.</summary>
    bool Keys { get; }

    /// <summary>The profiles.</summary>
    bool Profiles { get; }

    /// <summary>The concepts (they need their profiles).</summary>
    bool Concepts { get; }

    /// <summary>The settings.</summary>
    bool Settings { get; }

    /// <summary>Whether this choice can be saved: at least one part, and concepts only with their profiles.</summary>
    bool IsValid { get; }
}
