using TMConcept.Core.Activity;

namespace TMConcept.Tests.Fakes;

/// <summary>An activity panel that shows nothing and has no recent lines (the lines it was asked to show are kept).</summary>
internal sealed class FakeActivityFeed : IActivityFeed
{
    public event EventHandler<ActivityEntry>? Added
    {
        add { }
        remove { }
    }

    public List<string> Shown { get; } = [];

    public IReadOnlyList<ActivityEntry> Recent() => [];

    public void Show(ActivityLevel level, string text) => Shown.Add(text);
}
