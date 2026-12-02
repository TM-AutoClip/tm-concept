namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="VideoCost"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IVideoCost
{
    /// <summary>Id.</summary>
    Guid Id { get; }

    /// <summary>Video.</summary>
    Guid VideoId { get; }

    /// <summary>Step code.</summary>
    string Step { get; }

    /// <summary>The run behind it.</summary>
    Guid? RunId { get; }

    /// <summary>Cost (USD).</summary>
    decimal Usd { get; }

    /// <summary>Exact or computed from unit prices.</summary>
    bool Exact { get; }
}
