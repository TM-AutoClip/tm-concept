using TMConcept.Core.Engines;

namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="RenderOutcome"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IRenderOutcome
{
    /// <summary>See <see cref="RenderOutcome.Request"/>.</summary>
    EngineRenderRequest Request { get; }

    /// <summary>See <see cref="RenderOutcome.Repaired"/>.</summary>
    bool Repaired { get; }

    /// <summary>See <see cref="RenderOutcome.Input"/>.</summary>
    Render.RenderInput Input { get; }

    /// <summary>The engine's own code was rendered (<see cref="IVideoEngine.FallbackCode"/>): a local model's code failed the check, or its repaired code failed to render, or its video failed the frame check (<see cref="FrameFallback"/>).</summary>
    bool AppCode { get; }

    /// <summary>The rendered video failed the frame check (<see cref="FrameCheck"/>) and the app's own animation was rendered instead (a local model).</summary>
    bool FrameFallback { get; }

    /// <summary>The kept video has scenes that failed the frame check: an online model's video with fewer than <see cref="FrameCheckLimits.StopShare"/> of its scenes failing, or the app's own animation.</summary>
    bool FrameWeak { get; }

    /// <summary>The code prompt started with the engine's usage guide (<see cref="IVideoEngine.GuideOf"/>; 1 Dec 2026 review: HyperFrames has it only for an online model while three.js is installed), so the record's <see cref="PromptVersion"/> says which prompt wrote the code.</summary>
    bool EngineGuide { get; }

    /// <summary>The code prompt's version as the video's record keeps it: <see cref="VideoCodePrompt.Version"/>, with "+guide" after a usage guide.</summary>
    string PromptVersion { get; }

    /// <summary>The music chosen and laid under the scenes during the plan (0.1.45, <see cref="PlanContext.Music"/>); null otherwise.</summary>
    PreparedMusic? Music { get; }
}
