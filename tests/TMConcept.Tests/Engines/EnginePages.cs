using TMConcept.Core.Plans;
using TMConcept.Core.Render;
using TMConcept.Engines.Engines;

namespace TMConcept.Tests.Engines;

/// <summary>
/// The HyperFrames root page with the app's own texture layer (0.1.84: the page builder takes the texture service the engines get from the
/// container; the tests read the same page).
/// </summary>
internal static class EnginePages
{
    /// <summary>The texture layer the app registers.</summary>
    public static readonly IStyleTextureCss Textures = new StyleTextureCss();

    /// <summary>The template helper files the app registers.</summary>
    public static readonly ITemplateHelpers Helpers = new TemplateHelpers();

    /// <summary>The app's scene drawer (0.1.88: the page builder takes it instead of the former static class).</summary>
    public static readonly IPlanDrawer Drawer = new PlanDrawer();

    /// <summary>The root page of <paramref name="input"/>.</summary>
    public static string IndexHtml(RenderInput input) => HyperFramesEngine.IndexHtml(input, Textures, Drawer);
}
