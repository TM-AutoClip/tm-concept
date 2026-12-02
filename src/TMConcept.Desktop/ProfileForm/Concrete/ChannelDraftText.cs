using TMConcept.Core.Frames;
using TMConcept.Core.Profiles;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.ProfileForm;

/// <inheritdoc cref="IChannelDraftText" />
public sealed class ChannelDraftText(IAppText text, IFrameShapeCatalog frames) : ChannelDraftTextBase(text)
{
    /// <inheritdoc />
    protected override string FormatKey(VideoFormat format) => frames.Of(format).Key;
}
