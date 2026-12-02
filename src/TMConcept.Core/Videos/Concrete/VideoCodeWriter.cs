using Microsoft.Extensions.Logging;
using TMConcept.Core.Chat;
using TMConcept.Core.Costs;
using TMConcept.Core.Engines;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Styles;

namespace TMConcept.Core.Videos;

/// <summary>
/// The video code of a run (0.1.88, big classes 3: moved unchanged out of <see cref="VideoAssembler"/>). The safety check and the template
/// check run before anything is rejected, so one <see cref="EngineException"/> "check" carries every finding and the caller's single repair
/// sees them all (before the 0.1.19 review the template check ran only on code that passed the safety check: a repair that fixed the safety
/// finding then failed on a template rule it had never been told about). The message starts with <see cref="TemplateRejection"/> only when
/// every finding is a template one.
/// </summary>
public sealed class VideoCodeWriter(ICostCalculator costs, IStyleResolver styles, IVideoStyleCheck styleCheck, IImageUseCheck imageUse,
    IEngineCodeCheck codeCheck, IVideoFontFiles fonts, IVideoWorkLayout layout, ILogger<VideoCodeWriter> logger) : IVideoCodeWriter
{
    /// <summary>The start of the message of a code that breaks the template (told apart from a safety finding in the final error).</summary>
    private const string TemplateRejection = "The video code does not follow the template: ";

    /// <summary>The start of the message of a code that only fails to show the scene images.</summary>
    private const string ImageRejection = "The video code does not show the scene images: ";

    /// <inheritdoc />
    public async Task<string> AskAsync(IChatClient chat, ResolvedModel codeModel, string system, string user, IVideoStepProgress steps, Guid id,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(chat);
        ArgumentNullException.ThrowIfNull(codeModel);
        ArgumentNullException.ThrowIfNull(steps);

        // Logged before the call, as the concept run does: a code answer can take 10 minutes and be cut at max_tokens (thinking counts
        // toward it), so the log must say what budget and effort it ran with even when it never returns.
        var maxTokens = VideoCodeBudget.For(codeModel.Model);
        logger.LogInformation("Video {Video}: code with {Provider}/{Model}, max_tokens {MaxTokens}, effort {Effort}", id, codeModel.Model.Provider,
            codeModel.Model.Id, maxTokens, codeModel.Effort.Length > 0 ? codeModel.Effort : "automatic");
        ChatResponse answer;
        try
        {
            // The call's phase and tokens go to the screen with the run's progress (a code answer can take minutes).
            answer = await chat.SendAsync(new ChatRequest(system, user, CacheSystem: true, MaxOutputTokens: maxTokens,
                Effort: codeModel.Effort, Stream: true, Progress: new ForwardProgress<ChatProgress>(steps.Call)), cancellationToken).ConfigureAwait(false);
        }
        catch (Providers.ProviderException ex) when (ex.ChargedUsage is { } charged)
        {
            // A cut-off or refused code answer is billed: counted before the failure goes up.
            steps.Spend(new VideoCost { VideoId = id, Step = PipelineSteps.VideoCode, Usd = costs.Exact(codeModel.Model, charged), Exact = true });
            throw;
        }

        steps.Spend(new VideoCost
        {
            VideoId = id,
            Step = PipelineSteps.VideoCode,
            Usd = costs.Exact(codeModel.Model, answer.Usage, answer.ReportedCostUsd),
            Exact = true,
        });
        return codeCheck.ExtractCode(answer.Text);
    }

    /// <inheritdoc />
    public EngineRenderRequest Write(IVideoEngine engine, EngineRenderRequest request, IVideoSettings? style)
    {
        ArgumentNullException.ThrowIfNull(engine);
        ArgumentNullException.ThrowIfNull(request);
        var images = imageUse.Finding(engine.Dialect, request.Code, request.Input);
        if (style is not null)
        {
            var result = styleCheck.Check(request.Code, style, request.Input.Language);
            var safety = codeCheck.Check(engine.Dialect, result.Code, request.Mode);
            if (safety.Count > 0 || result.Findings.Count > 0 || images is not null)
            {
                var findings = safety.Concat(result.Findings).Concat(images is null ? [] : [images]).ToList();
                var message = safety.Count > 0 ? $"{engine.Name} code did not pass the safety check: "
                    : result.Findings.Count > 0 ? TemplateRejection : ImageRejection;
                throw new EngineException(message + string.Join(" · ", findings.Take(6))) { Code = "check", Findings = findings };
            }

            if (result.Fixes.Count > 0)
            {
                logger.LogInformation("{Count} colour(s) outside the template's palette were replaced: {Fixes}", result.Fixes.Count,
                    string.Join(" · ", result.Fixes.Take(8)));
                request = request with { Code = result.Code };
            }
        }

        else if (images is not null)
        {
            var findings = codeCheck.Check(engine.Dialect, request.Code, request.Mode).Append(images).ToList();
            var message = findings.Count > 1 ? $"{engine.Name} code did not pass the safety check: " : ImageRejection;
            throw new EngineException(message + string.Join(" · ", findings.Take(6))) { Code = "check", Findings = findings };
        }

        engine.WriteProject(request);
        return request;
    }

    /// <inheritdoc />
    public void PlaceFonts(string project, IIdentitySettings? style, string language)
    {
        if (style is null)
        {
            return;
        }

        var font = styles.Font(style, language);
        fonts.CopyTo(font, Path.Combine(project, VideoFontFiles.Folder));
        fonts.CopyTo(font, Path.Combine(layout.PublicFolder(project), VideoFontFiles.Folder));
    }

    /// <inheritdoc />
    public string StillFailing(EngineException again)
    {
        ArgumentNullException.ThrowIfNull(again);

        // Named after what is left: the first answer may have broken the safety rules only, and the repair the template only.
        return again.Message.StartsWith(TemplateRejection, StringComparison.Ordinal)
            ? "The video code still did not follow the template after the repair and was not run: "
            : again.Message.StartsWith(ImageRejection, StringComparison.Ordinal)
                ? "The video code still did not show the scene images after the repair and was not run: "
                : "The video code still did not pass the safety check after the repair and was not run: ";
    }
}
