namespace TMConcept.Core.Documents;

/// <summary>The read side of <see cref="GroundingDocument"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IGroundingDocument
{
    /// <summary>See <see cref="GroundingDocument.Number"/>.</summary>
    int Number { get; }

    /// <summary>See <see cref="GroundingDocument.Id"/>.</summary>
    Guid Id { get; }

    /// <summary>See <see cref="GroundingDocument.Title"/>.</summary>
    string Title { get; }
}
