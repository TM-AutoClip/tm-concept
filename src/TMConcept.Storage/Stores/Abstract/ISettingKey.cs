using TMConcept.Storage.Backup;

namespace TMConcept.Storage.Stores;

/// <summary>A key of the settings table (or a prefix of several) and the backup part it belongs to.</summary>
internal interface ISettingKey
{
    /// <summary>The key, or the prefix.</summary>
    string Name { get; }

    /// <summary>Whether the name is a prefix.</summary>
    bool Prefix { get; }

    /// <summary>The backup part.</summary>
    BackupPart Part { get; }
}
