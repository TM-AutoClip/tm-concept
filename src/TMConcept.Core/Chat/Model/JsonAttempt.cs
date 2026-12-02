namespace TMConcept.Core.Chat;

/// <summary>
/// One attempt of <see cref="IJsonAnswerRetry"/>: what was read from the answer (null: it could not be read, the same request is sent again)
/// and the answer's text as it came (kept masked when it could not be read, G8).
/// </summary>
public sealed record JsonAttempt<T>(T? Read, string Answer) : IJsonAttempt<T>
    where T : class;
