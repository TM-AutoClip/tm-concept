namespace TMConcept.Storage.Backup;

/// <summary>The parts of a backup (catalog data; <see cref="BackupTables"/> and <see cref="Stores.SettingKeys"/> name one for every table and key).</summary>
internal static class BackupParts
{
    /// <summary>API keys and everything that works as a key (local servers' tokens, sign-ins): only when chosen.</summary>
    public static BackupPart Keys { get; } = new("keys", c => c.Keys);

    /// <summary>Profiles with their model choices, choices and documents.</summary>
    public static BackupPart Profiles { get; } = new("profiles", c => c.Profiles);

    /// <summary>Concepts, the queue, the videos and their costs, ratings, wishes, runs: they belong to profiles, so they need both.</summary>
    public static BackupPart Concepts { get; } = new("concepts", c => c.Concepts && c.Profiles);

    /// <summary>The app's settings with the pronunciation dictionary, the voice samples and the templates.</summary>
    public static BackupPart Settings { get; } = new("settings", c => c.Settings);

    /// <summary>The backup's own bookkeeping (the stored backup key, the last times): never in a backup.</summary>
    public static BackupPart Never { get; } = new("never", _ => false);
}
