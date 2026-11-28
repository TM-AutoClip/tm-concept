using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Profiles;
using TMConcept.Core.Render;

namespace TMConcept.Core.Styles;

/// <summary>
/// The profile's background music and reference video (<see cref="VideoMedia"/>, kind <see cref="ProfileChoiceKind.Media"/>). A damaged
/// value, or an unknown music source, is logged and reads as an empty choice (no music, no reference).
/// </summary>
public sealed class VideoMediaStore(IProfileChoiceRows rows, ILogger<VideoMediaStore> logger) : ProfileChoiceStoreBase<VideoMedia>(rows, logger)
{
    /// <inheritdoc />
    protected override ProfileChoiceKind Kind => ProfileChoiceKind.Media;

    /// <inheritdoc />
    protected override JsonTypeInfo<VideoMedia> Json => CoreJsonContext.Default.VideoMedia;

    /// <inheritdoc />
    protected override VideoMedia Empty() => new();

    /// <inheritdoc />
    protected override bool Valid(VideoMedia value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value.Music is null || Enum.IsDefined(value.Music.Source);
    }

    /// <inheritdoc />
    protected override VideoMedia Complete(VideoMedia value)
    {
        ArgumentNullException.ThrowIfNull(value);
        value.Music ??= new VideoMusic();
        return value;
    }
}
