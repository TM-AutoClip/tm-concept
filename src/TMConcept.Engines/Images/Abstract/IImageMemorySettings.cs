namespace TMConcept.Engines.Images;

/// <summary>The memory margins of the image planner.</summary>
public interface IImageMemorySettings
{
    /// <summary>The graphics memory a picture needs besides the weights.</summary>
    long CardWorkingBytes { get; }

    /// <summary>The least working memory a run is started with.</summary>
    long MinimumWorkingBytes { get; }

    /// <summary>Main memory left for the rest of the computer.</summary>
    long MainMemoryHeadroomBytes { get; }
}
