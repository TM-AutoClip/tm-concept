namespace TMConcept.Storage.Backup;

/// <summary>
/// Every table of the database with its backup part, in the order a copy is cleared (rows that point at others first). Before S4 the tables
/// were written out by hand in the clean-up and again in the restore check (the restore check missed the document pages); a new table now
/// goes here once, and BackupTablesTests fails while one is missing.
/// </summary>
internal static class BackupTables
{
    /// <summary>The tables (catalog data).</summary>
    public static IReadOnlyList<BackupTable> All { get; } =
    [
        BackupTable.Of(db => db.ModelAccess, BackupParts.Keys),
        BackupTable.Of(db => db.ApiKeys, BackupParts.Keys),

        BackupTable.Of(db => db.QueueItems, BackupParts.Concepts),
        BackupTable.Of(db => db.VideoCosts, BackupParts.Concepts),
        BackupTable.Of(db => db.Videos, BackupParts.Concepts),
        BackupTable.Of(db => db.Embeddings, BackupParts.Concepts),
        BackupTable.Of(db => db.Concepts, BackupParts.Concepts),
        BackupTable.Of(db => db.TopicSuggestions, BackupParts.Concepts),
        BackupTable.Of(db => db.ConceptWishes, BackupParts.Concepts),
        BackupTable.Of(db => db.VideoRatings, BackupParts.Concepts),
        BackupTable.Of(db => db.Runs, BackupParts.Concepts),

        BackupTable.Of(db => db.DocumentChunkVectors, BackupParts.Profiles),
        BackupTable.Of(db => db.DocumentChunks, BackupParts.Profiles),
        BackupTable.Of(db => db.DocumentPages, BackupParts.Profiles),
        BackupTable.Of(db => db.Documents, BackupParts.Profiles),
        BackupTable.Of(db => db.ProfileStepModels, BackupParts.Profiles),
        BackupTable.Of(db => db.ProfileChoices, BackupParts.Profiles),
        BackupTable.Of(db => db.Profiles, BackupParts.Profiles),

        BackupTable.Of(db => db.Settings, BackupParts.Settings),
        BackupTable.Of(db => db.MusicSettings, BackupParts.Settings),
        BackupTable.Of(db => db.Pronunciations, BackupParts.Settings),
        BackupTable.Of(db => db.VoiceSamples, BackupParts.Settings),
        BackupTable.Of(db => db.VideoStyles, BackupParts.Settings),
    ];
}
