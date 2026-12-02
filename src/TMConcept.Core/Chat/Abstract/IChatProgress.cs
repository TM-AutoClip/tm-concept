namespace TMConcept.Core.Chat;

/// <summary>The read side of <see cref="ChatProgress"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IChatProgress
{
    /// <summary>See <see cref="ChatProgress.Phase"/>.</summary>
    ChatPhase Phase { get; }

    /// <summary>See <see cref="ChatProgress.Elapsed"/>.</summary>
    TimeSpan Elapsed { get; }

    /// <summary>See <see cref="ChatProgress.ApproxTokens"/>.</summary>
    int ApproxTokens { get; }

    /// <summary>See <see cref="ChatProgress.Text"/>.</summary>
    string Text { get; }
}
