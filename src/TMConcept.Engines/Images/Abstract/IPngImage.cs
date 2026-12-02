namespace TMConcept.Engines.Images;

/// <summary>Answers one question about a PNG picture: is it a single colour from corner to corner (a blank picture of sd-cli)?</summary>
public interface IPngImage
{
    /// <summary>Whether the PNG file is one colour from corner to corner (false when it cannot be read).</summary>
    bool IsSingleColour(string file);

    /// <summary>Whether the PNG bytes are one colour from corner to corner (false when they cannot be read).</summary>
    bool IsSingleColour(ReadOnlySpan<byte> png);
}
