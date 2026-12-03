namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="MusicTranslation"/> (music 2).</summary>
public interface IMusicTranslation
{
    /// <summary>The English texts, one per asked text, in its order.</summary>
    IReadOnlyList<string> Texts { get; }

    /// <summary>What the call cost (0 for a model on this computer).</summary>
    decimal Usd { get; }

    /// <summary>The model that translated (its name).</summary>
    string Model { get; }
}
