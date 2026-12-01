using TMConcept.Core.Models;

namespace TMConcept.Tests.Fakes;

/// <summary>
/// Answers the memory question from a script (the last answer repeats) and keeps every question with the clock's time when it was asked.
/// With <see cref="Hold"/> it does not answer until the token is canceled (an open dialog). <see cref="Nobody"/> is a handler with nobody to
/// ask (the waiter fails at once, as in night mode).
/// </summary>
internal sealed class FakeShortfallHandler(params MemoryShortfallChoice[] answers) : IMemoryShortfallHandler
{
    /// <summary>A new handler with nobody to ask.</summary>
    public static FakeShortfallHandler Nobody => new() { Attended = false };

    private readonly Queue<MemoryShortfallChoice> _answers = new(answers);
    private MemoryShortfallChoice _last = answers.Length > 0 ? answers[^1] : MemoryShortfallChoice.Cancel;

    public List<MemoryShortfall> Asked { get; } = [];

    public List<DateTimeOffset> AskedAt { get; } = [];

    public TimeProvider Clock { get; init; } = TimeProvider.System;

    public bool Hold { get; init; }

    public bool Attended { get; init; } = true;

    /// <summary>Runs when a question comes, before it is answered (the user closes something meanwhile).</summary>
    public Action? OnAsk { get; set; }

    public async Task<MemoryShortfallChoice> AskAsync(MemoryShortfall shortfall, CancellationToken cancellationToken)
    {
        Asked.Add(shortfall);
        AskedAt.Add(Clock.GetUtcNow());
        OnAsk?.Invoke();
        if (Hold)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }

        if (_answers.Count > 0)
        {
            _last = _answers.Dequeue();
        }

        return _last;
    }
}
