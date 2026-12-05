using Microsoft.Extensions.Logging;
using TMConcept.Core.Chat;
using TMConcept.Core.Costs;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Providers;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Covers;

/// <summary>
/// <see cref="ICoverWriter"/> with the chosen cover text model (plan 0.1.93): one call with the answer's schema, effort low like the other
/// short writers (<see cref="IChatEffortPolicy.Cheap"/>). A local model takes the card through the chat client's own lease and gives it
/// back with the answer. Every call is paid into the run's progress as <see cref="PipelineSteps.CoverText"/>, also a failed one that was billed.
/// </summary>
public sealed class ModelCoverWriter(ICoverPrompt prompt, IChatClientFactory chats, ICostCalculator costs, IChatEffortPolicy efforts,
    ILogger<ModelCoverWriter> logger) : CoverWriterBase(prompt)
{
    /// <inheritdoc />
    protected override async Task<string> AskAsync(CoverBrief brief, ResolvedModel model, string user, IVideoStepProgress steps,
        CancellationToken cancellationToken)
    {
        var client = chats.Create(model.Model, model.Key.Secret);
        try
        {
            var answer = await client.SendAsync(new ChatRequest(Prompt.System, user, Schema: Schema(), MaxOutputTokens: Prompt.OutputTokens, Effort: efforts.Cheap(model.Model)),
                cancellationToken).ConfigureAwait(false);
            steps.Spend(new VideoCost
            {
                VideoId = brief.VideoId,
                Step = PipelineSteps.CoverText,
                Usd = costs.Exact(model.Model, answer.Usage, answer.ReportedCostUsd),
                Exact = true,
            });
            logger.LogInformation("Cover text written by {Provider}/{Model}: {Input} input and {Output} output tokens", model.Model.Provider, model.Model.Id,
                answer.Usage.Input, answer.Usage.Output);
            return answer.Text;
        }
        catch (ProviderException ex) when (ex.ChargedUsage is { } charged)
        {
            steps.Spend(new VideoCost { VideoId = brief.VideoId, Step = PipelineSteps.CoverText, Usd = costs.Exact(model.Model, charged), Exact = true });
            throw;
        }
    }
}
