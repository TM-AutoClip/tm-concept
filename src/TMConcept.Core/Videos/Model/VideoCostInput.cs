using TMConcept.Core.Concepts;
using TMConcept.Core.Engines;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;
using TMConcept.Core.Render;
using TMConcept.Core.Scenes;

namespace TMConcept.Core.Videos;

/// <summary>
/// One concept as the estimate sees it, with the models chosen on the page (null = the step is off): its scenes as written (the images are
/// made from these), as narrated (the template's spoken closing added) and the timed input of the code call (a silent scene as long as its
/// text takes to say). <see cref="IVideoCostLine"/> reads it.
/// </summary>
public sealed record VideoCostInput(Concept Concept, Profile Profile, IVideoEngine? Engine, CatalogModel? Code, CatalogModel? Image, CatalogModel? Speech,
    bool Subtitles, Styles.IVideoSettings? Style, IReadOnlyList<Scene> Scenes, IReadOnlyList<Scene> Spoken, RenderInput Input) : IVideoCostInput
{
    /// <summary>The cover text model chosen on the page (plan 0.1.93; null = no cover: the page fills it while "Kapak da üret" is on, 0.1.94).</summary>
    public CatalogModel? CoverText { get; init; }

    /// <summary>The cover image model chosen on the page (plan 0.1.93; null = no cover).</summary>
    public CatalogModel? CoverImage { get; init; }
}
