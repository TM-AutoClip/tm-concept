using TMConcept.Core.Chat;

namespace TMConcept.Providers.Google;

/// <summary>A parsed Gemini <c>generateContent</c> answer (plan 0.1.98).</summary>
public sealed record GeminiAnswer(string Text, string FinishReason, string BlockReason, ChatUsage Usage, (int Status, string Raw)? Error, bool Streamed,
    int SkippedEvents = 0) : IGeminiAnswer;
