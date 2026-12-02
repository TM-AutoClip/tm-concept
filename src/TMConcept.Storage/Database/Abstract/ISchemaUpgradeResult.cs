namespace TMConcept.Storage.Database;

/// <summary>What a schema upgrade did: the step the file had, the steps applied and where the copy made before it went.</summary>
public interface ISchemaUpgradeResult
{
    /// <summary>The step the file had before (empty for a new file).</summary>
    string From { get; }

    /// <summary>The steps applied, oldest first (empty when the file was up to date).</summary>
    IReadOnlyList<string> Applied { get; }

    /// <summary>The copy kept before the upgrade; null when none was made.</summary>
    string? Backup { get; }
}
