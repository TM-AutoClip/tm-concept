namespace TMConcept.Core.Engines;

/// <summary>The contract of <see cref="EngineProgressParser"/>: reads progress from engine output.</summary>
public interface IEngineProgressParser
{
    /// <summary>The event of a line; <c>null</c> when the line is not an event.</summary>
    EngineEvent? Parse(string? line);
}
