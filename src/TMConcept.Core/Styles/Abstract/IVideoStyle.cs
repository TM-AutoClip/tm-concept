namespace TMConcept.Core.Styles;

/// <summary>The read side of <see cref="VideoStyle"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IVideoStyle
{
    /// <summary>Id.</summary>
    Guid Id { get; }

    /// <summary>Name the user gives it (at most <see cref="VideoStyleLimits.NameMax"/> characters).</summary>
    string Name { get; }

    /// <summary>The channel's identity.</summary>
    TemplateIdentity Identity { get; }

    /// <summary>How the videos are produced.</summary>
    ProductionSettings Production { get; }

    /// <summary>Created (UTC).</summary>
    DateTimeOffset CreatedAtUtc { get; }

    /// <summary>Last change (UTC).</summary>
    DateTimeOffset UpdatedAtUtc { get; }
}
