namespace TMConcept.Core.DiskSpace;

/// <summary>The read side of <see cref="DiskUse"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IDiskUse
{
    /// <summary>See <see cref="DiskUse.ProfileName"/>.</summary>
    string ProfileName { get; }

    /// <summary>See <see cref="DiskUse.Step"/>.</summary>
    string Step { get; }

    /// <summary>A need of the app itself.</summary>
    bool IsApp { get; }
}
