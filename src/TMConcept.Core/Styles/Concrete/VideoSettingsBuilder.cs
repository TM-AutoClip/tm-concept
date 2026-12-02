using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using TMConcept.Core.Render;

namespace TMConcept.Core.Styles;

/// <summary>
/// Collects the parts of a video's settings from the <see cref="IVideoChoiceSource"/>s (S1, 28 Nov 2026) and freezes them
/// (<see cref="Build"/>): every part is copied, so the settings never change when a template or a profile choice is edited afterwards.
/// A part no source set keeps its default (no music, no reference, the AI chooses the style).
/// </summary>
public sealed class VideoSettingsBuilder : IVideoSettingsBuilder
{
    /// <summary>The template (identity and production); null = none chosen or deleted (<see cref="Problem"/> says which).</summary>
    public VideoStyle? Template { get; private set; }

    /// <summary>Why there is no template.</summary>
    public VideoSettingsProblem Problem { get; private set; } = VideoSettingsProblem.NoTemplate;

    /// <summary>The look.</summary>
    public VideoLook Look { get; set; } = new();

    /// <summary>The music and reference.</summary>
    public VideoMedia Media { get; set; } = new();

    /// <summary>Uses <paramref name="template"/> (null = <paramref name="missing"/>: none chosen, or deleted).</summary>
    public void UseTemplate(VideoStyle? template, VideoSettingsProblem missing)
    {
        Template = template;
        Problem = template is null ? missing : VideoSettingsProblem.None;
    }

    /// <summary>The frozen settings (copies of every part); none without a template.</summary>
    public VideoSettingsOutcome Build()
    {
        if (Template is null)
        {
            return new VideoSettingsOutcome(null, Problem == VideoSettingsProblem.None ? VideoSettingsProblem.NoTemplate : Problem);
        }

        var media = Copy(Media, CoreJsonContext.Default.VideoMedia) ?? new VideoMedia();
        media.Music ??= new VideoMusic();
        return new VideoSettingsOutcome(new VideoSettings
        {
            Template = VideoStyleRules.Copy(Template),
            Look = Copy(Look, CoreJsonContext.Default.VideoLook) ?? new VideoLook(),
            Media = media,
        }, VideoSettingsProblem.None);
    }

    private static T? Copy<T>(T value, JsonTypeInfo<T> json) => JsonSerializer.Deserialize(JsonSerializer.Serialize(value, json), json);
}
