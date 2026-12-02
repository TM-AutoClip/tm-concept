namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="TimeNote"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface ITimeNote
{
    /// <summary>Id.</summary>
    Guid Id { get; }

    /// <summary>The moment in the video, milliseconds.</summary>
    long AtMs { get; }

    /// <summary>The scene at that moment (1-based).</summary>
    int Scene { get; }

    /// <summary>The note.</summary>
    string Text { get; }

    /// <summary>When it was written (UTC).</summary>
    DateTimeOffset CreatedAtUtc { get; }
}
