using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using TMConcept.Core.Render;

namespace TMConcept.Core.Styles;

/// <summary>Builds the settings of one video from its template and the profile's look and media (code layout: callers depend on this contract).</summary>
public interface IVideoSettingsBuilder
{
    /// <summary>The template (identity and production); null = none chosen or deleted (<see cref="Problem"/> says which).</summary>
    VideoStyle? Template { get; }

    /// <summary>Why there is no template.</summary>
    VideoSettingsProblem Problem { get; }

    /// <summary>The look.</summary>
    VideoLook Look { get; set; }

    /// <summary>The music and reference.</summary>
    VideoMedia Media { get; set; }

    /// <summary>Uses <paramref name="template"/> (null = <paramref name="missing"/>: none chosen, or deleted).</summary>
    void UseTemplate(VideoStyle? template, VideoSettingsProblem missing);

    /// <summary>The frozen settings (copies of every part); none without a template.</summary>
    VideoSettingsOutcome Build();
}
