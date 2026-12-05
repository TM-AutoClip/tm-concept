using TMConcept.Core.Costs;
using TMConcept.Core.Plans;
using TMConcept.Core.Profiles;

namespace TMConcept.Core.Videos;

/// <inheritdoc cref="IPlanPartsCost" />
public sealed class PlanPartsCost(ICostCalculator costs, IPlanPrompt plans, Lengths.IVideoLengthCatalog lengths, Plans.IPlanDrawer drawer,
    IJobShape shape) : IPlanPartsCost
{
    /// <summary>Fewest output tokens of one part's plan answer (a few short scene plans).</summary>
    public const long OutputMin = 2_000;

    /// <inheritdoc />
    public int Parts(VideoCostInput input) => Of(input).Count;

    /// <inheritdoc />
    public CostEstimate Calls(VideoCostInput input, bool repair)
    {
        ArgumentNullException.ThrowIfNull(input);
        var parts = Of(input);
        if (parts.Count == 0 || input.Code is not { } code)
        {
            return CostEstimate.Zero;
        }

        var timed = input.Input;
        var system = costs.Tokens(plans.System(plans.ContextOf(input.Style, false, timed.Width, timed.Height, input.Profile.ContentKind,
            shape.SecondsOf(new JobShapeSource(input.Profile, input.Concept)))), ContentLanguages.English);
        var scenes = timed.Scenes.Select(s => new PlanScene(s.Number, s.DurationSeconds, s.Visual, PlanTiming.Sentences(s.Caption, null), s.Visual)).ToList();
        var total = CostEstimate.Zero;
        foreach (var part in parts)
        {
            var mine = scenes.Skip(part.Start).Take(part.Count).Select((s, i) => s with { Number = i + 1 }).ToList();
            var user = costs.Tokens(plans.User(timed.Title, timed.Language, input.Style, mine, part), input.Profile.ContentLanguage);

            // The first part writes the shared system text into the cache, the later parts read it (the planner sends it with CacheSystem).
            var call = costs.EstimateChat(code, system + user, part.Number == 1 ? 0 : system, OutputMin, PlanLimits.OutputTokens);
            if (repair)
            {
                // A part's one repair repeats its prompt with the answer it repairs: the high end only.
                var again = costs.EstimateChat(code, system + user + PlanLimits.OutputTokens, system, 0, PlanLimits.OutputTokens);
                call = call with { MaxUsd = call.MaxUsd + again.MaxUsd };
            }

            total = total.Plus(call);
        }

        return total;
    }

    /// <summary>The plan's parts as the planner makes them (none when the app does not draw the video or no code model is chosen).</summary>
    private List<PlanPart> Of(VideoCostInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        return input.Code is null || input.Engine is null || !drawer.Draws(input.Engine.Dialect, input.Style)
            ? []
            : [.. PlanParts.Of(input.Input.Scenes.Count, lengths.Of(shape.SecondsOf(new JobShapeSource(input.Profile, input.Concept))).PlanScenesPerCall)];
    }
}
