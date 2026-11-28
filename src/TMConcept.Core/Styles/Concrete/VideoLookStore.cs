using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Profiles;
using TMConcept.Core.Render;

namespace TMConcept.Core.Styles;

/// <summary>
/// The profile's look (<see cref="VideoLook"/>, kind <see cref="ProfileChoiceKind.Look"/>). A damaged value, or an unknown style or motion,
/// is logged and reads as the default look (the AI chooses, normal motion, finishing on).
/// </summary>
public sealed class VideoLookStore(IProfileChoiceRows rows, ILogger<VideoLookStore> logger) : ProfileChoiceStoreBase<VideoLook>(rows, logger)
{
    /// <inheritdoc />
    protected override ProfileChoiceKind Kind => ProfileChoiceKind.Look;

    /// <inheritdoc />
    protected override JsonTypeInfo<VideoLook> Json => CoreJsonContext.Default.VideoLook;

    /// <inheritdoc />
    protected override VideoLook Empty() => new();

    /// <inheritdoc />
    protected override bool Valid(VideoLook value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return Enum.IsDefined(value.DrawStyle) && Enum.IsDefined(value.Motion);
    }
}
