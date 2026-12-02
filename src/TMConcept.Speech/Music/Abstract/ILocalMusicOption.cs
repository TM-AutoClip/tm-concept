namespace TMConcept.Speech.Music;

/// <summary>One command line option of a local music model.</summary>
public interface ILocalMusicOption
{
    /// <summary>The option's name.</summary>
    string Name { get; }

    /// <summary>Its value (empty: a switch).</summary>
    string Value { get; }

    /// <summary>Whether the value is a path in the family's folder.</summary>
    bool InFamilyFolder { get; }
}
