using TMConcept.Core.Costs;
using TMConcept.Core.Engines;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;
using TMConcept.Core.Render;

namespace TMConcept.Core.Videos;

/// <inheritdoc cref="IVideoCodeCost" />
public sealed class VideoCodeCost(ICostCalculator costs, IVideoCodePrompt codePrompt) : IVideoCodeCost
{
    /// <inheritdoc />
    public CostEstimate Code(RenderInput input, string language, IVideoEngine? engine, CatalogModel code, bool subtitles, Styles.IVideoSettings? style = null)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(code);
        subtitles = style?.Subtitles ?? subtitles;
        var (system, user) = Prompt(input, language, engine, subtitles, style);

        // The high end is the call's whole budget: 14 000 tokens used to be counted, but real answers with thinking were cut at 32 000.
        long most = VideoCodeBudget.For(code);
        var first = costs.EstimateChat(code, system + user, 0, VideoCostEstimator.CodeOutputMin, most);

        // One repair may follow a rejected check: its cost is the high end only.
        var repair = costs.EstimateChat(code, system + user + most, system, 0, most);
        return first with { MaxUsd = first.MaxUsd + repair.MaxUsd };
    }

    /// <inheritdoc />
    public CostEstimate Call(RenderInput input, string language, IVideoEngine? engine, CatalogModel code, bool subtitles, Styles.IVideoSettings? style = null)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(code);
        var (system, user) = Prompt(input, language, engine, subtitles, style);
        return costs.EstimateChat(code, system + user, 0, VideoCostEstimator.CodeOutputMin, VideoCodeBudget.For(code));
    }

    /// <summary>The tokens of the code prompt's system and user parts.</summary>
    private (long System, long User) Prompt(RenderInput input, string language, IVideoEngine? engine, bool subtitles, Styles.IVideoSettings? style)
    {
        subtitles = style?.Subtitles ?? subtitles;
        var system = engine is null ? 0 : costs.Tokens(codePrompt.System(engine, subtitles, style, language), ContentLanguages.English);
        var user = costs.Tokens(codePrompt.User(RenderInputBuilder.ForEngine(input, subtitles), subtitles), language);
        return (system, user);
    }
}
