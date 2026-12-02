namespace TMConcept.Core.Documents;

/// <summary>The read side of <see cref="GroundingPassage"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IGroundingPassage
{
    /// <summary>See <see cref="GroundingPassage.Document"/>.</summary>
    int Document { get; }

    /// <summary>See <see cref="GroundingPassage.Locator"/>.</summary>
    string Locator { get; }

    /// <summary>See <see cref="GroundingPassage.Text"/>.</summary>
    string Text { get; }

    /// <summary>See <see cref="GroundingPassage.ChunkId"/>.</summary>
    Guid ChunkId { get; }
}
