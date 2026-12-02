namespace TMConcept.Speech.Music;

/// <summary>Where rakkase and ACE-Step live in the tools folder.</summary>
public interface IRakkaseLayout
{
    /// <summary>The root folder.</summary>
    string Root { get; }

    /// <summary>rakkase's script.</summary>
    string Script { get; }

    /// <summary>ACE-Step's environment.</summary>
    string Environment { get; }

    /// <summary>The environment's Python.</summary>
    string Python { get; }

    /// <summary>The checkpoints folder.</summary>
    string Checkpoints { get; }

    /// <summary>The downloads folder.</summary>
    string Downloads { get; }
}
