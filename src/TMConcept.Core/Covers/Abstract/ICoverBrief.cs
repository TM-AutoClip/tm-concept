namespace TMConcept.Core.Covers;

/// <summary>The read side of <see cref="CoverBrief"/> (code layout: every record is bound to a contract of its own).</summary>
public interface ICoverBrief
{
    /// <summary>See <see cref="CoverBrief.VideoId"/>.</summary>
    Guid VideoId { get; }

    /// <summary>See <see cref="CoverBrief.Title"/>.</summary>
    string Title { get; }

    /// <summary>See <see cref="CoverBrief.Topic"/>.</summary>
    string Topic { get; }

    /// <summary>See <see cref="CoverBrief.Narration"/>.</summary>
    string Narration { get; }

    /// <summary>See <see cref="CoverBrief.Language"/>.</summary>
    string Language { get; }

    /// <summary>See <see cref="CoverBrief.Frame"/>.</summary>
    string Frame { get; }
}
