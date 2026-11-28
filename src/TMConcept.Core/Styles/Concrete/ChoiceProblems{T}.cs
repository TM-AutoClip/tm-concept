namespace TMConcept.Core.Styles;

/// <summary><see cref="IChoiceProblems{T}"/> over the checks of DI, in their registration order (the first problem is shown first).</summary>
/// <typeparam name="T">The choice checked.</typeparam>
public sealed class ChoiceProblems<T>(IEnumerable<IChoiceCheck<T>> checks) : IChoiceProblems<T>
    where T : class
{
    private readonly IReadOnlyList<IChoiceCheck<T>> _checks = checks.ToList();

    /// <inheritdoc />
    public IReadOnlyList<VideoStyleProblem> Problems(T value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return _checks.SelectMany(c => c.Check(value)).ToList();
    }
}
