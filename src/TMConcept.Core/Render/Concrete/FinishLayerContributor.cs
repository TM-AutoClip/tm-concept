using TMConcept.Core.Styles;

namespace TMConcept.Core.Render;

/// <summary>
/// The finishing layer of a video drawn by the app (F12, 0.1.43, <see cref="RenderFinish"/>): the style's effects
/// (<see cref="DrawStyleDefinition.Finish"/>) seeded by the style and the video's title (<see cref="RenderFinishBuilder"/>). None when the
/// video's look has its finishing off (the profile's choice on the video page), for "AI chooses" without a chosen preset, and for a style
/// without effects.
/// </summary>
public sealed class FinishLayerContributor : IRenderStyleContributor
{
    /// <inheritdoc />
    public int Order => 10;

    /// <inheritdoc />
    public void Contribute(RenderInput input, IVideoSettings settings)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(settings);
        if (input.Style is not { } style)
        {
            return;
        }

        if (!settings.Finish || settings.DrawStyle == DrawStyle.Auto)
        {
            style.Finish = null;
            return;
        }

        var definition = DrawStyles.Of(settings.DrawStyle);
        style.Finish = RenderFinishBuilder.Build(definition.Finish, definition.Key + "|" + (input.Title ?? string.Empty));
    }
}
