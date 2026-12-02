namespace TMConcept.Core.Videos;

/// <summary>The common part of the video code prompt's parts: a missing context is a contract break.</summary>
public abstract class VideoCodePromptSectionBase : IVideoCodePromptSection
{
    /// <inheritdoc />
    public abstract int Order { get; }

    /// <inheritdoc />
    public string? Text(VideoCodeContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return Write(context);
    }

    /// <summary>The part's own text; null = not in this prompt.</summary>
    protected abstract string? Write(VideoCodeContext context);
}
