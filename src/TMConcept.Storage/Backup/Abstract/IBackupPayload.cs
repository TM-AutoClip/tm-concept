namespace TMConcept.Storage.Backup;

/// <summary>The opened inside of a backup file: its header, the database key, the database copy and the copied files; cleared after use.</summary>
internal interface IBackupPayload
{
    /// <summary>The header.</summary>
    BackupHeader Header { get; }

    /// <summary>The database key (32 bytes).</summary>
    byte[] Key { get; }

    /// <summary>The bytes of the database copy.</summary>
    ReadOnlyMemory<byte> Database { get; }

    /// <summary>The bytes of the copied files, one after another.</summary>
    ReadOnlySpan<byte> Images { get; }

    /// <summary>Overwrites the plain bytes and the key with zeros.</summary>
    void Clear();
}
