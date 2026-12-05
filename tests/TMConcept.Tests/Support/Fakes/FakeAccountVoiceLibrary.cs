using TMConcept.Core.Speech;

namespace TMConcept.Tests.Fakes;

/// <summary>An account voice library whose read gives <see cref="Answer"/>, or throws <see cref="Failure"/> when it is set; no voices listed.</summary>
internal sealed class FakeAccountVoiceLibrary : IAccountVoiceLibrary
{
    public event EventHandler<string>? Changed;

    /// <summary>What a read answers (when <see cref="Failure"/> is null).</summary>
    public AccountVoiceRefresh Answer { get; set; } = new(true, 0, string.Empty);

    /// <summary>When set, a read throws it.</summary>
    public Exception? Failure { get; set; }

    public bool Supports(string provider) => true;

    public IReadOnlyList<AccountVoice> Voices(string provider) => [];

    public bool IsDue(string provider) => true;

    public Task LoadAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task ReadAgainAsync(string provider, CancellationToken cancellationToken) => RefreshAsync(provider, cancellationToken);

    public Task<AccountVoiceRefresh> RefreshAsync(string provider, CancellationToken cancellationToken)
    {
        if (Failure is { } failure)
        {
            throw failure;
        }

        Changed?.Invoke(this, provider);
        return Task.FromResult(Answer);
    }
}
