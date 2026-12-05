using TMConcept.Core.Concepts;
using TMConcept.Core.Engines;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;
using TMConcept.Core.Render;
using TMConcept.Core.Scenes;

namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="VideoCostInput"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IVideoCostInput
{
    /// <summary>See <see cref="VideoCostInput.Concept"/>.</summary>
    Concept Concept { get; }

    /// <summary>See <see cref="VideoCostInput.Profile"/>.</summary>
    Profile Profile { get; }

    /// <summary>See <see cref="VideoCostInput.Engine"/>.</summary>
    IVideoEngine? Engine { get; }

    /// <summary>See <see cref="VideoCostInput.Code"/>.</summary>
    CatalogModel? Code { get; }

    /// <summary>See <see cref="VideoCostInput.Image"/>.</summary>
    CatalogModel? Image { get; }

    /// <summary>See <see cref="VideoCostInput.Speech"/>.</summary>
    CatalogModel? Speech { get; }

    /// <summary>See <see cref="VideoCostInput.Subtitles"/>.</summary>
    bool Subtitles { get; }

    /// <summary>See <see cref="VideoCostInput.Style"/>.</summary>
    Styles.IVideoSettings? Style { get; }

    /// <summary>See <see cref="VideoCostInput.Scenes"/>.</summary>
    IReadOnlyList<Scene> Scenes { get; }

    /// <summary>See <see cref="VideoCostInput.Spoken"/>.</summary>
    IReadOnlyList<Scene> Spoken { get; }

    /// <summary>See <see cref="VideoCostInput.Input"/>.</summary>
    RenderInput Input { get; }

    /// <summary>See <see cref="VideoCostInput.CoverText"/>.</summary>
    CatalogModel? CoverText { get; }

    /// <summary>See <see cref="VideoCostInput.CoverImage"/>.</summary>
    CatalogModel? CoverImage { get; }
}
