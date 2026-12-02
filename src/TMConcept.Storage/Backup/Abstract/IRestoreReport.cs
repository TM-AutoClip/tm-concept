namespace TMConcept.Storage.Backup;

/// <summary>What a backup file holds (before a restore) or what a restore brought back.</summary>
public interface IRestoreReport
{
    /// <summary>When the backup was made (UTC); null when the file does not say.</summary>
    DateTimeOffset? CreatedAtUtc { get; }

    /// <summary>The parts it holds.</summary>
    BackupContents Contents { get; }

    /// <summary>API keys.</summary>
    int Keys { get; }

    /// <summary>Profiles.</summary>
    int Profiles { get; }

    /// <summary>Copied files.</summary>
    int Images { get; }

    /// <summary>Concepts.</summary>
    int Concepts { get; }

    /// <summary>Video records.</summary>
    int Videos { get; }
}
