namespace TMConcept.Core.Engines;

/// <summary>The read side of <see cref="EngineEvent"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IEngineEvent
{
    /// <summary>Progress 0..1 (null when unknown).</summary>
    double? Ratio { get; }

    /// <summary>Short message.</summary>
    string Message { get; }

    /// <summary>The engine finished.</summary>
    bool Done { get; }

    /// <summary>Error text when it failed.</summary>
    string? Error { get; }

    /// <summary>The engine stopped after a cancel request.</summary>
    bool Canceled { get; }
}
