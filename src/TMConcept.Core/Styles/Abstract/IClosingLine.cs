namespace TMConcept.Core.Styles;

/// <summary>The read side of <see cref="ClosingLine"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IClosingLine
{
    /// <summary>Which sentence.</summary>
    ClosingPhrase Phrase { get; }

    /// <summary>With "subscribe" (YouTube).</summary>
    string Subscribe { get; }

    /// <summary>With "follow" (Instagram, TikTok).</summary>
    string Follow { get; }
}
