namespace TMConcept.Core.Engines;

/// <summary>The read side of <see cref="EngineStatus"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IEngineStatus
{
    /// <summary>See <see cref="EngineStatus.Ready"/>.</summary>
    bool Ready { get; }

    /// <summary>See <see cref="EngineStatus.Missing"/>.</summary>
    IReadOnlyList<string> Missing { get; }
}
