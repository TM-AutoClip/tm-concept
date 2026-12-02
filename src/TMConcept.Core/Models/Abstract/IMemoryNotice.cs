namespace TMConcept.Core.Models;

/// <summary>The read side of <see cref="MemoryNotice"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IMemoryNotice
{
    /// <summary>What happened.</summary>
    MemoryNoticeKind Kind { get; }

    /// <summary>The model's display name.</summary>
    string ModelName { get; }

    /// <summary>The model's key (provider/id), to tell repeated lines apart.</summary>
    string ModelKey { get; }

    /// <summary>The reading's number (<see cref="MemoryNoticeKind.Measuring"/>), from 1.</summary>
    int Step { get; }

    /// <summary>Of how many readings before the user is asked.</summary>
    int Of { get; }

    /// <summary>How long the wait is (<see cref="MemoryNoticeKind.Settling"/>, <see cref="MemoryNoticeKind.Retrying"/>).</summary>
    TimeSpan Wait { get; }

    /// <summary>Where the weights went (<see cref="MemoryNoticeKind.Placed"/>).</summary>
    MemoryPlacement Placement { get; }

    /// <summary>The figures (<see cref="MemoryNoticeKind.Asking"/>, <see cref="MemoryNoticeKind.Failed"/>, <see cref="MemoryNoticeKind.Canceled"/>).</summary>
    MemoryShortfall? Shortfall { get; }
}
