using TMConcept.Core.Diagnostics;

namespace TMConcept.Core.Chat;

/// <summary>The app's JSON answer retry: the first attempt and <see cref="ExtraAttempts"/> more.</summary>
public sealed class JsonAnswerRetry(IFailedAnswerLog failed) : JsonAnswerRetryBase(failed)
{
    /// <summary>Attempts after the first one.</summary>
    public const int ExtraAttempts = 2;

    /// <inheritdoc />
    public override int Attempts => 1 + ExtraAttempts;
}
