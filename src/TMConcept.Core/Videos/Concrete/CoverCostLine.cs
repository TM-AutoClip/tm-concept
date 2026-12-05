using TMConcept.Core.Costs;
using TMConcept.Core.Covers;
using TMConcept.Core.Models;

namespace TMConcept.Core.Videos;

/// <summary>
/// The cover of one video (plan 0.1.93): the cover text call (the prompt of <see cref="ICoverPrompt"/> with the narration, a short answer)
/// and, at most, its one repair (the same prompt again with a full answer: <see cref="CostEstimate.MaxUsd"/> counts both calls), plus one
/// picture at the online image model's price (a local text or image model costs nothing). Nothing when the page chose no cover models.
/// </summary>
public sealed class CoverCostLine(ICostCalculator costs, ICoverPrompt prompt) : IVideoCostLine
{
    /// <inheritdoc />
    public int Order => 700;

    /// <inheritdoc />
    public CostEstimate Estimate(VideoCostInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.CoverText is not { } text || input.CoverImage is not { } image)
        {
            return CostEstimate.Zero;
        }

        var language = input.Profile.ContentLanguage;
        var narration = string.Join(' ', input.Spoken.Select(s => s.Narration));
        var brief = new CoverBrief(Guid.Empty, input.Concept.Title, input.Concept.Topic, narration, language, string.Empty);
        var tokens = costs.Tokens(prompt.System + prompt.User(brief, []), language);

        // One call; the repair, only when the first answer needs it, sends the prompt again and may take the whole output limit. The low end
        // is the first call alone, the high end both (a model on this computer has no price: its estimate is zero).
        var first = costs.EstimateChat(text, tokens, 0, prompt.OutputTokens / 4, prompt.OutputTokens);
        var repair = costs.EstimateChat(text, tokens, 0, prompt.OutputTokens, prompt.OutputTokens);
        var call = first with { MaxUsd = first.MaxUsd + repair.MaxUsd, OutputTokensMax = first.OutputTokensMax + repair.OutputTokensMax };
        return image is { Origin: not ModelOrigin.Local } online ? call.Plus(new CostEstimate(online.ImageUsd, online.ImageUsd, 0, 0, 0)) : call;
    }
}
