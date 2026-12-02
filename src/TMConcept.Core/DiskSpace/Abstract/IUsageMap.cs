namespace TMConcept.Core.DiskSpace;

/// <summary>The read side of <see cref="UsageMap"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IUsageMap
{
    /// <summary>See <see cref="UsageMap.Uses"/>.</summary>
    IReadOnlyDictionary<string, IReadOnlyList<DiskUse>> Uses { get; }
}
