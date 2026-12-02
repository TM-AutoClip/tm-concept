namespace TMConcept.Speech.Music;

/// <summary>One weights file of the local music model.</summary>
public interface IRakkaseWeight
{
    /// <summary>Where it goes.</summary>
    string Target { get; }

    /// <summary>Its file name.</summary>
    string File { get; }

    /// <summary>Its address.</summary>
    Uri Url { get; }

    /// <summary>Its SHA-256.</summary>
    string Sha256 { get; }

    /// <summary>Its size.</summary>
    long Bytes { get; }
}
