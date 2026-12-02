using TMConcept.Core.Engines;
using TMConcept.Core.Render;

namespace TMConcept.Core.Plans;

/// <summary>The contract of <see cref="PlanDrawer"/>: the app's scene drawer and whether a video is drawn by it.</summary>
public interface IPlanDrawer
{
    /// <summary>The drawer's code (the scene file).</summary>
    string Code { get; }

    /// <summary>The world map script.</summary>
    string WorldScript { get; }

    /// <summary>Whether <paramref name="code"/> is the app's drawer.</summary>
    bool IsDrawer(string? code);

    /// <summary>Whether a scene of <paramref name="input"/> needs the world map.</summary>
    bool NeedsWorld(RenderInput input);

    /// <summary>Whether a video with <paramref name="engine"/> and <paramref name="style"/> is drawn by the app.</summary>
    bool Draws(IEngineDialect engine, Styles.IProductionSettings? style);
}
