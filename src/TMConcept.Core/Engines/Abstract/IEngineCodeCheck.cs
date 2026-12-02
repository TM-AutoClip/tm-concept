namespace TMConcept.Core.Engines;

/// <summary>The contract of <see cref="EngineCodeCheck"/>: the static check of the code a model wrote, before it is written and run.</summary>
public interface IEngineCodeCheck
{
    /// <summary>The findings of free code (empty = passed).</summary>
    IReadOnlyList<string> Check(IEngineDialect engine, string? code);

    /// <summary>The findings of <paramref name="code"/> for <paramref name="engine"/> in <paramref name="mode"/> (empty = passed).</summary>
    IReadOnlyList<string> Check(IEngineDialect engine, string? code, EngineCodeMode mode);

    /// <summary>The code from a model answer: the first code fence when there is one, otherwise the whole text.</summary>
    string ExtractCode(string? answer);
}
