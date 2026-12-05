using TMConcept.Core.Diagnostics;

namespace TMConcept.Core.Covers;

/// <summary>
/// A cover could not be made (plan 0.1.93): the text model's answer stayed unusable after its one repair, the image model has no engine
/// here or made no file. A cover failure never fails its video: the cover step logs it and marks the video coverless.
/// </summary>
public sealed class CoverException : ConceptException
{
    /// <summary>Creates.</summary>
    public CoverException()
    {
    }

    /// <summary>Creates.</summary>
    public CoverException(string message)
        : base(message)
    {
    }

    /// <summary>Creates.</summary>
    public CoverException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
