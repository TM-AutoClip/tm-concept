using TMConcept.Core.Chat;
using TMConcept.Core.Engines;
using TMConcept.Core.Models;
using TMConcept.Core.Styles;

namespace TMConcept.Core.Videos;

/// <summary>
/// The video code of a run (0.1.88, big classes 3: a part of the video assembly, was in <see cref="VideoAssembler"/>): the code call to the
/// model, the checks before the project is written, and the template's font in the project.
/// </summary>
public interface IVideoCodeWriter
{
    /// <summary>
    /// Asks <paramref name="chat"/> for the video code (paid; every call is spent in <paramref name="steps"/>, also a cut-off one; the call's
    /// phase and tokens are reported while it streams); returns the code from the answer.
    /// </summary>
    Task<string> AskAsync(IChatClient chat, ResolvedModel codeModel, string system, string user, IVideoStepProgress steps, Guid id,
        CancellationToken cancellationToken);

    /// <summary>
    /// Writes the project after the safety check (the engine's) and, with a template, the template check; one <see cref="EngineException"/>
    /// "check" carries every finding. Colours outside the palette are replaced first.
    /// </summary>
    EngineRenderRequest Write(IVideoEngine engine, EngineRenderRequest request, IVideoSettings? style);

    /// <summary>The template's font in the project (<c>fonts/</c> and <c>public/fonts/</c>); nothing without a template.</summary>
    void PlaceFonts(string project, IIdentitySettings? style, string language);

    /// <summary>The start of the final error after a repair that still failed, named after what is left (template, images or safety).</summary>
    string StillFailing(EngineException again);
}
