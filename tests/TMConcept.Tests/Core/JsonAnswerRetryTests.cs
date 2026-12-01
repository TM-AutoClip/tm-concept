using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using TMConcept.Core.Chat;
using TMConcept.Core.Diagnostics;
using TMConcept.Core.Providers;

namespace TMConcept.Tests.Core;

/// <summary>
/// The one retry rule for JSON answers: the same request again at most twice, then a clear "parse" error; every unreadable answer is kept
/// (0.1.77 G8).
/// </summary>
public sealed class JsonAnswerRetryTests
{
    private readonly KeptAnswers _kept = new();

    private JsonAnswerRetry Retry => new(_kept);

    [Fact]
    public async Task AReadableFirstAnswerIsNotAskedAgain()
    {
        var calls = 0;
        var result = await Retry.RunAsync("Test", (_, _) => { calls++; return Task.FromResult(new JsonAttempt<string>("ok", "{\"ok\":1}")); },
            NullLogger.Instance, CancellationToken.None);

        result.ShouldBe("ok");
        calls.ShouldBe(1);
        _kept.Answers.ShouldBeEmpty();
    }

    [Fact]
    public async Task AnUnreadableAnswerIsAskedAgainUpToTwiceMoreAndKept()
    {
        var numbers = new List<int>();
        var result = await Retry.RunAsync("Test", (n, _) =>
        {
            numbers.Add(n);
            return Task.FromResult(new JsonAttempt<string>(n < 3 ? null : "third", "answer " + n));
        }, NullLogger.Instance, CancellationToken.None);

        result.ShouldBe("third");
        numbers.ShouldBe([1, 2, 3]);
        _kept.Answers.ShouldBe([("Test (attempt 1)", "answer 1"), ("Test (attempt 2)", "answer 2")]);
    }

    [Fact]
    public async Task ThreeUnreadableAnswersEndWithAParseError()
    {
        var calls = 0;
        var retry = Retry;
        var error = await Should.ThrowAsync<ProviderException>(() =>
            retry.RunAsync<string>("Test", (_, _) => { calls++; return Task.FromResult(new JsonAttempt<string>(null, "not json")); }, NullLogger.Instance,
                CancellationToken.None));

        error.Code.ShouldBe("parse");
        calls.ShouldBe(retry.Attempts);
        retry.Attempts.ShouldBe(3);
        _kept.Answers.Count.ShouldBe(3);
    }

    [Fact]
    public async Task AProviderErrorIsNotRetried()
    {
        var calls = 0;
        await Should.ThrowAsync<ProviderException>(() => Retry.RunAsync<string>("Test", (_, _) =>
        {
            calls++;
            throw new ProviderException("no") { Code = "auth" };
        }, NullLogger.Instance, CancellationToken.None));

        calls.ShouldBe(1);
        _kept.Answers.ShouldBeEmpty();
    }

    private sealed class KeptAnswers : IFailedAnswerLog
    {
        public List<(string What, string Answer)> Answers { get; } = [];

        public void Keep(string what, string answer) => Answers.Add((what, answer));

        public IReadOnlyList<string> Files() => [];
    }
}
