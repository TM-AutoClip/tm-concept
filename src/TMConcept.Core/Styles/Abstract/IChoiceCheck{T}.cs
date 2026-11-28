namespace TMConcept.Core.Styles;

/// <summary>
/// One rule of what a video choice may hold (S1, 28 Nov 2026, B3 of the code layout report; before, one static method checked a template
/// and its music together): a template's name, palette, font and values, a profile's music. Every rule comes from DI; a new one (the main
/// music, an effect) is a new class, read by <see cref="IChoiceProblems{T}"/>.
/// </summary>
/// <typeparam name="T">The choice checked.</typeparam>
public interface IChoiceCheck<in T>
    where T : class
{
    /// <summary>What is wrong with <paramref name="value"/>; empty when nothing is.</summary>
    IEnumerable<VideoStyleProblem> Check(T value);
}
