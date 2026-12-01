using TMConcept.Core.Diagnostics;

namespace TMConcept.Tests;

/// <summary>A failed answer log that keeps nothing, for tests that build a class by hand (DI gives the real one).</summary>
internal sealed class DiscardedFailedAnswers : IFailedAnswerLog
{
    public void Keep(string what, string answer)
    {
    }

    public IReadOnlyList<string> Files() => [];
}
