namespace TMConcept.Core.Styles;

/// <summary>Every <see cref="IChoiceCheck{T}"/> of a choice, in their order (S1, 28 Nov 2026): why it cannot be saved or used.</summary>
/// <typeparam name="T">The choice checked.</typeparam>
public interface IChoiceProblems<in T>
    where T : class
{
    /// <summary>Why <paramref name="value"/> cannot be saved; empty when it can.</summary>
    IReadOnlyList<VideoStyleProblem> Problems(T value);
}
