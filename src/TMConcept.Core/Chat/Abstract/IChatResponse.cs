namespace TMConcept.Core.Chat;

/// <summary>The read side of <see cref="ChatResponse"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IChatResponse
{
    /// <summary>See <see cref="ChatResponse.Text"/>.</summary>
    string Text { get; }

    /// <summary>See <see cref="ChatResponse.Usage"/>.</summary>
    ChatUsage Usage { get; }

    /// <summary>See <see cref="ChatResponse.ReportedCostUsd"/>.</summary>
    decimal? ReportedCostUsd { get; }

    /// <summary>See <see cref="ChatResponse.StopReason"/>.</summary>
    string StopReason { get; }

    /// <summary>See <see cref="ChatResponse.RequestId"/>.</summary>
    string RequestId { get; }
}
