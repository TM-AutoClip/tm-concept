namespace TMConcept.Core.Images;

/// <summary>The read side of <see cref="ImageResult"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IImageResult
{
    /// <summary>See <see cref="ImageResult.File"/>.</summary>
    string File { get; }

    /// <summary>See <see cref="ImageResult.CostUsd"/>.</summary>
    decimal CostUsd { get; }
}
