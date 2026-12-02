using TMConcept.Core.Engines;
using TMConcept.Core.Render;
using TMConcept.Core.Styles;
using TMConcept.Core.Chat;

namespace TMConcept.Core.Videos;

/// <summary>
/// F without a model (0.1.88, big classes 3: moved unchanged out of <see cref="VideoAssembler"/>): the kept code is written with the new
/// input into <c>&lt;work&gt;/project</c> (whatever is already there, the scene images, stays) and rendered once. A failure is not repaired:
/// a repair would be a paid call. Without subtitles the engine gets the input without captions, as at the first make; the video's template
/// snapshot (when it has one) gives the input its tokens and the project its font again. The kept code already passed the template check
/// when it was made.
/// </summary>
public sealed class KeptCodeRenderer(IStyleResolver styles, IRenderStyleBuilder renderStyle, Plans.IPlanDrawer drawer, IVideoWorkLayout layout,
    IRenderRequests requests, IVideoCodeWriter writer, ITextBoost boost) : IKeptCodeRenderer
{
    /// <inheritdoc />
    public async Task<RenderOutcome> RenderAsync(IVideoEngine engine, string code, VideoOptions options, RenderInput input, string work,
        IVideoStepProgress steps, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(engine);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(steps);
        renderStyle.Apply(input, options.Settings);
        if (!drawer.IsDrawer(code))
        {
            requests.DropFinish(input);
        }

        await boost.BoostAsync(input, work, cancellationToken).ConfigureAwait(false);
        writer.PlaceFonts(layout.Project(work), options.Settings, input.Language);
        var request = requests.Create(layout.Project(work), code, RenderInputBuilder.ForEngine(input, styles.SubtitlesOn(options)), layout.SilentVideo(work))
            with { Mode = options.CodeMode };
        try
        {
            engine.WriteProject(request);
            await engine.RenderAsync(request, new ForwardProgress<EngineEvent>(e => steps.Report(VideoStepKind.Render, e.Ratio ?? 0, e.Message)), cancellationToken)
                .ConfigureAwait(false);
        }
        catch (EngineException ex)
        {
            throw new VideoException("Render of the kept code failed: " + ex.Message, ex) { Code = ex.Code == "check" ? "code" : "render" };
        }

        steps.Finish(VideoStepKind.Render);
        return new RenderOutcome(request, false, input);
    }
}
