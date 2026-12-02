namespace TMConcept.Storage.Database;

/// <summary>What an open database file says about its schema: whether it has tables, its newest step and the steps it still lacks.</summary>
internal interface ISchemaState
{
    /// <summary>Whether the file has any table.</summary>
    bool HasTables { get; }

    /// <summary>The newest step the file records (empty when none).</summary>
    string Last { get; }

    /// <summary>The steps still to apply, oldest first.</summary>
    IReadOnlyList<string> Pending { get; }
}
