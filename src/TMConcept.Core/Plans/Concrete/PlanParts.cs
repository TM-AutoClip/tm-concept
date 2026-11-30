namespace TMConcept.Core.Plans;

/// <summary>
/// The parts of a scene plan (release 4): a video of more than <c>perCall</c> scenes is planned in the fewest parts of at most that many
/// scenes, as even as possible (50 scenes at 14 = 13 + 13 + 12 + 12; never a short last part of 8 scenes after three full ones, so every
/// call has about the same story weight). One part for every video up to <c>perCall</c> scenes, so a short video is one call as before.
/// The answers of the parts are kept as one text joined by <see cref="Separator"/> (a previewed plan is planned again part by part).
/// </summary>
public static class PlanParts
{
    /// <summary>Joins the parts' answers in the kept plan text (a line no JSON answer has).</summary>
    public const string Separator = "\n<<<tm-plan-part>>>\n";

    /// <summary>The parts of a plan of <paramref name="scenes"/> scenes at most <paramref name="perCall"/> each (none for no scene).</summary>
    public static IReadOnlyList<PlanPart> Of(int scenes, int perCall)
    {
        if (scenes <= 0)
        {
            return [];
        }

        var parts = (int)Math.Ceiling(scenes / (double)Math.Max(1, perCall));
        var size = scenes / parts;
        var larger = scenes % parts;
        var list = new List<PlanPart>(parts);
        var start = 0;
        for (var i = 0; i < parts; i++)
        {
            var count = size + (i < larger ? 1 : 0);
            list.Add(new PlanPart(i + 1, parts, start, count, scenes));
            start += count;
        }

        return list;
    }

    /// <summary>
    /// The answers of a kept plan text, one per part; a text with another number of parts (or none) gives no answers, so every part is planned
    /// again.
    /// </summary>
    public static IReadOnlyList<string> Answers(string? kept, int parts)
    {
        if (string.IsNullOrWhiteSpace(kept))
        {
            return [];
        }

        var answers = kept.Split(Separator);
        return answers.Length == parts ? answers : [];
    }
}
