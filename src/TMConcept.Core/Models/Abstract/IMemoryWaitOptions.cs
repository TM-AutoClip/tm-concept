namespace TMConcept.Core.Models;

/// <summary>The read side of <see cref="MemoryWaitOptions"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IMemoryWaitOptions
{
    /// <summary>After a model was unloaded: the wait before the first reading (drivers give memory back lazily).</summary>
    TimeSpan Settle { get; }

    /// <summary>Not enough at the first reading: the wait before the second one.</summary>
    TimeSpan Recheck { get; }

    /// <summary>After the user chose Retry: the wait before the next reading.</summary>
    TimeSpan Retry { get; }
}
