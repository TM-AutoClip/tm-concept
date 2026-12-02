namespace TMConcept.Core.Concepts;

/// <summary>The read side of <see cref="ConceptWish"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IConceptWish
{
    /// <summary>Id.</summary>
    Guid Id { get; }

    /// <summary>The profile it was asked for.</summary>
    Guid ProfileId { get; }

    /// <summary>The instruction as the user wrote it (one line).</summary>
    string Text { get; }

    /// <summary>When it was asked (UTC).</summary>
    DateTimeOffset CreatedAtUtc { get; }
}
