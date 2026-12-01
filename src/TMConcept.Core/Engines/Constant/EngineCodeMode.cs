namespace TMConcept.Core.Engines;

/// <summary>
/// How the code model writes a video's code (1 Dec 2026, the developer: "kod modele göre üretilir belirtilir"); kept with the video in its
/// <see cref="Videos.VideoOptions.CodeMode"/>, so each version says how its code was made. New values are added at the end.
/// </summary>
public enum EngineCodeMode
{
    /// <summary>The model writes the engine's code freely (an online model; and every model on an engine without templates).</summary>
    Free = 0,

    /// <summary>
    /// Strict: the model only fills in the parameters of the app's fixed, tested templates (a model running on this computer, on an engine
    /// that has templates: Three.js, <see cref="IVideoEngine.CodeMode"/>).
    /// </summary>
    Templates = 1,
}
