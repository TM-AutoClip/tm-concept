namespace TMConcept.Core.Plans;

/// <summary>
/// With subtitles on, the bottom of the frame is theirs: no box and no point that shows text (its label, or a pin, label or counter at it) lower
/// than <see cref="PlanCheck.TextBottom"/> (0.75 in a tall video, 0.7 in a wide one since 0.1.71, where two subtitle lines reach higher). Map
/// places are fitted by the app into the safe area above the subtitles and are not checked here.
/// </summary>
public sealed class SubtitleAreaRule : PlanRuleBase
{
    /// <inheritdoc />
    public override int Order => 50;

    /// <inheritdoc />
    protected override IEnumerable<string> Find(IReadOnlyList<PlanItem> items, PlanCheck check)
    {
        if (!check.Subtitles)
        {
            yield break;
        }

        var bottom = check.TextBottom;
        foreach (var (scene, plan) in Scenes(items, check))
        {
            var texted = plan.Beats.SelectMany(b => b.Actions).Where(a => a.Type is PlanActions.Pin or PlanActions.Label or PlanActions.Counter)
                .Select(a => a.At).ToHashSet(StringComparer.Ordinal);
            foreach (var anchor in plan.Anchors.Where(a => a.Y is { } y && y > bottom && (a.Label.Length > 0 || texted.Contains(a.Id))))
            {
                yield return string.Create(C,
                    $"scene {scene}: the point {Quote(anchor.Id)} with text is at y {anchor.Y:0.##}, in the bottom part kept for the subtitles (y at most {bottom:0.##})");
            }

            foreach (var node in plan.Nodes.Where(n => n.Y > bottom))
            {
                yield return string.Create(C,
                    $"scene {scene}: the box {Quote(node.Id)} is at y {node.Y:0.##}, in the bottom part kept for the subtitles (y at most {bottom:0.##})");
            }
        }
    }
}
