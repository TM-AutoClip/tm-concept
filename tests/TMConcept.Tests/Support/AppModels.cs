using TMConcept.Core.AppOllama;

namespace TMConcept.Tests;

/// <summary>
/// The app's own Ollama models as the tests use them (0.1.88: the set and its advisor were static classes; one instance for the whole test run,
/// as the app keeps one in its container).
/// </summary>
internal static class AppModels
{
    /// <summary>Every model the app offers for its own Ollama copy.</summary>
    public static IAppModelSet Set { get; } = new AppModelSet();

    /// <summary>What a model needs and whether it fits a card.</summary>
    public static IAppModelAdvisor Advisor { get; } = new AppModelAdvisor(Set);
}
