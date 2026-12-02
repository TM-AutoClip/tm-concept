using Microsoft.Extensions.Logging;
using TMConcept.Core.Chat;
using TMConcept.Core.Engines;
using TMConcept.Core.Models;
using TMConcept.Core.Render;
using TMConcept.Core.Styles;

namespace TMConcept.Core.Videos;

/// <summary>
/// E + F (0.1.88, big classes 3: moved unchanged out of <see cref="VideoAssembler"/>): the video code from the code model for the input (paid;
/// every call is spent in the run's steps, also a cut-off one; the call's phase and tokens are reported while it streams), written into
/// <c>&lt;work&gt;/project</c> after the safety check (a rejected code gets one repair), then the render (a failed render gets one repair with
/// its error text, unless the code was repaired already). Without subtitles (<see cref="IStyleResolver.SubtitlesOn"/>) the prompt and the
/// engine get the input without captions (<see cref="RenderInputBuilder.ForEngine"/>), so the code cannot draw the narration. With a
/// template (<see cref="VideoOptions.Settings"/>) the input gets its tokens (<see cref="RenderStyleBuilder"/>), the prompt its block, the project
/// its font, and the code the template check after the safety check (<see cref="VideoStyleCheck"/>: a finding takes the same single repair;
/// colours outside the palette are replaced without one). With scene images the code must show them (<see cref="ImageUseCheck"/>, a finding
/// like the others). 20 Nov 2026: a model on this computer gets no repair after a failed check: the app's own animation is rendered at
/// once (<see cref="IVideoEngine.FallbackCode"/>, until then only after a second failure). After the render one frame from the middle of
/// every scene is checked (<see cref="IFrameFindings"/>): a near-empty frame, or one that does not show its scene image, makes a local model's
/// video render again with the app's own animation (<see cref="RenderOutcome.FrameFallback"/>). An online model's video stops with the
/// reason ("frames"; no paid repair, the developer's decision) only when most of its scenes fail (<see cref="FrameCheckLimits.StopShare"/>;
/// the 0.1.30 review: one title card or one split layout must not throw away a paid video while the limits are not tuned on real online
/// renders); fewer failing scenes keep the video with a warning (<see cref="RenderOutcome.FrameWeak"/>), as does the app's own animation
/// when it fails the check. A local model's code that fails to render gets its free repair, and when that fails too the app's own animation
/// is rendered (the decision that a local model falls back to it).
/// </summary>
public sealed class CodeRenderer(IChatClientFactory chats, IStyleResolver styles, IRenderStyleBuilder renderStyle, IVideoCodePrompt codePrompt,
    IVideoCodeRepair codeRepair, IVideoWorkLayout layout, IRenderRequests requests, IVideoCodeWriter writer, IAppAnimation animation,
    IFrameFindings frames, ITextBoost boost, ILogger<CodeRenderer> logger) : ICodeRenderer
{
    /// <inheritdoc />
    public async Task<RenderOutcome> RenderAsync(IVideoEngine engine, ResolvedModel codeModel, VideoOptions options, RenderInput input, string work,
        Guid id, IVideoStepProgress steps, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(engine);
        ArgumentNullException.ThrowIfNull(codeModel);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(steps);
        var subtitles = styles.SubtitlesOn(options);
        var style = options.Settings;
        renderStyle.Apply(input, style);
        requests.DropFinish(input);
        await boost.BoostAsync(input, work, cancellationToken).ConfigureAwait(false);
        var chat = chats.Create(codeModel.Model, codeModel.Key.Secret);
        var local = codeModel.Model.RunsHere;
        options.CodeMode = engine.CodeMode(local); // 1 Dec 2026: free code or the engine's templates, kept with the version
        var system = codePrompt.System(engine, subtitles, style, input.Language, local);
        var repaired = false;
        var appCode = false;
        steps.Report(VideoStepKind.Code, 0.1);
        var engineInput = RenderInputBuilder.ForEngine(input, subtitles);
        writer.PlaceFonts(layout.Project(work), style, input.Language);
        var code = await writer.AskAsync(chat, codeModel, system, codePrompt.User(engineInput, subtitles), steps, id, cancellationToken).ConfigureAwait(false);
        var request = requests.Create(layout.Project(work), code, engineInput, layout.SilentVideo(work)) with { Mode = options.CodeMode };
        try
        {
            request = writer.Write(engine, request, style);
        }
        catch (EngineException ex) when (ex.Code == "check" && local)
        {
            // A free model on this computer: its repair copied the example rather than fixing the design (19 Nov 2026), so the app's own
            // simple animation is used at once (the same checks, nothing is weakened).
            await File.WriteAllTextAsync(Path.Combine(work, RunFolders.Rejected + "1.txt"), code, cancellationToken).ConfigureAwait(false);
            request = animation.Write(engine, request, style) ?? throw new VideoException("The video code did not pass the check and the app's own animation "
                + "did not either: " + string.Join(" · ", ex.Findings.Take(4))) { Code = "code" };
            logger.LogWarning("The local model's video code failed the check ({Findings}); the app's own animation is used",
                string.Join(" · ", ex.Findings.Take(4)));
            appCode = true;
        }
        catch (EngineException ex) when (ex.Code == "check")
        {
            await File.WriteAllTextAsync(Path.Combine(work, RunFolders.Rejected + "1.txt"), code, cancellationToken).ConfigureAwait(false);
            logger.LogWarning("The video code was rejected; asking for one repair: {Findings}", string.Join(" · ", ex.Findings.Take(4)));
            code = await writer.AskAsync(chat, codeModel, system, codeRepair.Request(engine, code, ex.Findings), steps, id, cancellationToken)
                .ConfigureAwait(false);
            request = request with { Code = code };
            repaired = true;
            try
            {
                request = writer.Write(engine, request, style);
            }
            catch (EngineException again) when (again.Code == "check")
            {
                await File.WriteAllTextAsync(Path.Combine(work, RunFolders.Rejected + "2.txt"), code, cancellationToken).ConfigureAwait(false);
                throw new VideoException(writer.StillFailing(again) + string.Join(" · ", again.Findings.Take(4))) { Code = "code" };
            }
        }

        steps.Finish(VideoStepKind.Code);

        // F. render (+ one repair with the error text)
        var engineProgress = new ForwardProgress<EngineEvent>(e => steps.Report(VideoStepKind.Render, e.Ratio ?? 0, e.Message));
        try
        {
            await engine.RenderAsync(request, engineProgress, cancellationToken).ConfigureAwait(false);
        }
        catch (EngineException ex) when (ex.Code == "render" && appCode)
        {
            // The app's own code is not sent to the model for a repair.
            throw new VideoException("Render failed: " + ex.Message, ex) { Code = "render" };
        }
        catch (EngineException ex) when (ex.Code == "render" && !repaired)
        {
            logger.LogWarning("Render failed; asking for one repair: {Error}", ex.Message);
            code = await writer.AskAsync(chat, codeModel, system, codeRepair.Request(code, ex.Message), steps, id, cancellationToken).ConfigureAwait(false);
            request = request with { Code = code };
            repaired = true;
            try
            {
                request = writer.Write(engine, request, style);
                await engine.RenderAsync(request, engineProgress, cancellationToken).ConfigureAwait(false);
            }
            catch (EngineException again) when (local)
            {
                // A free model on this computer: its repair did not pass the check or did not render either, so the app's own animation is used.
                logger.LogWarning("The local model's repaired video code failed too ({Error}); the app's own animation is used", again.Message);
                await File.WriteAllTextAsync(Path.Combine(work, RunFolders.Rejected + "2.txt"), code, cancellationToken).ConfigureAwait(false);
                request = animation.Write(engine, request, style) ?? throw new VideoException("Render failed after the repair: " + again.Message, again)
                {
                    Code = again.Code == "check" ? "code" : "render",
                };
                appCode = true;
                await animation.RenderAsync(engine, request, engineProgress, cancellationToken).ConfigureAwait(false);
            }
            catch (EngineException again)
            {
                throw new VideoException("Render failed after the repair: " + again.Message, again) { Code = again.Code == "check" ? "code" : "render" };
            }
        }
        catch (EngineException ex)
        {
            throw new VideoException("Render failed: " + ex.Message, ex) { Code = ex.Code == "check" ? "code" : "render" };
        }

        // The frame check: what the video really shows.
        var frameFallback = false;
        var frameWeak = false;
        var (findings, seen) = await frames.FindAsync(request, cancellationToken).ConfigureAwait(false);
        if (findings.Count > 0 && appCode)
        {
            // The app's own animation is what it is: kept, with the warning.
            logger.LogWarning("The app's own animation does not pass the frame check either ({Findings}); it is kept", string.Join(" · ", findings));
            frameWeak = true;
        }
        else if (findings.Count > 0 && local)
        {
            logger.LogWarning("The local model's video does not show its scenes ({Findings}); it is rendered again with the app's own animation",
                string.Join(" · ", findings));
            request = animation.Write(engine, request, style) ?? throw new VideoException("The rendered video does not show its scenes: " + string.Join("; ", findings))
            {
                Code = "frames",
            };
            await animation.RenderAsync(engine, request, engineProgress, cancellationToken).ConfigureAwait(false);
            appCode = true;
            frameFallback = true;
        }
        else if (findings.Count > seen * FrameCheckLimits.StopShare)
        {
            logger.LogError(Activity.LogEvents.OnScreen, "The rendered video does not show {Failed} of its {Seen} scenes ({Findings}); the video is stopped",
                findings.Count, seen, string.Join(" · ", findings));
            throw new VideoException("The rendered video does not show its scenes: " + string.Join("; ", findings)) { Code = "frames" };
        }
        else if (findings.Count > 0)
        {
            logger.LogWarning(Activity.LogEvents.OnScreen, "The rendered video does not show {Failed} of its {Seen} scenes ({Findings}); it is kept with a warning",
                findings.Count, seen, string.Join(" · ", findings));
            frameWeak = true;
        }

        steps.Finish(VideoStepKind.Render);
        return new RenderOutcome(request, repaired, input) { AppCode = appCode, FrameFallback = frameFallback, FrameWeak = frameWeak, EngineGuide = engine.GuideOf(local).Length > 0 };
    }
}
