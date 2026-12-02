using System.Globalization;
using System.Text;
using Shouldly;
using TMConcept.Core.Plans;
using TMConcept.Core.Profiles;
using TMConcept.Core.References;
using TMConcept.Core.Styles;

namespace TMConcept.Tests.Core.Snapshots;

/// <summary>
/// Code layout 2: the plan prompt's user text became parts from DI (<see cref="IPlanUserSection"/>). The text must stay the same byte for
/// byte (plan prompt version 9 is kept on every video): every case is compared with the method as it was (copied below as the frozen snapshot; a new plan prompt version changes it with it, on purpose).
/// </summary>
public sealed class PlanUserSnapshotTests
{
    [Fact]
    public void ThePlanUserTextIsTheSameAsBefore()
    {
        IReadOnlyList<PlanScene> scenes =
        [
            new(1, 4.25, "a map «of» the walls", ["The army marched.", "The walls held."], "old walls at dawn"),
            new(2, 6, "ships on rollers", ["In 1453 the ships crossed the hill."], string.Empty),
            new(3, 3.5, "the gate", [], "a gate"),
        ];
        var reference = new ReferenceTempoProfile { Peaks = [0.1, 0.12, 0.55, 0.95] };
        IVideoSettings?[] styles =
        [
            null, Styled.Of(draw: DrawStyle.StickFigure), Styled.Of(draw: DrawStyle.PixelArt), Styled.Of(draw: DrawStyle.Auto, chosen: "warm ink"),
            Styled.Of(draw: DrawStyle.Auto), Styled.Of(draw: DrawStyle.Flat, reference: reference),
        ];
        PlanPart?[] parts = [null, new PlanPart(1, 1, 0, 3, 3), new PlanPart(1, 3, 0, 3, 9), new PlanPart(2, 3, 3, 3, 9), new PlanPart(3, 3, 6, 3, 9)];
        foreach (var style in styles)
        {
            foreach (var part in parts)
            {
                foreach (var language in new[] { ContentLanguages.English, ContentLanguages.Turkish })
                {
                    Styled.PlanPrompt.User("Siege «of» the city", language, style, scenes, part)
                        .ShouldBe(UserBefore("Siege «of» the city", language, style, scenes, part));
                    Styled.PlanPrompt.User("One", language, style, [scenes[0]], part).ShouldBe(UserBefore("One", language, style, [scenes[0]], part));
                }
            }
        }
    }

    private static string UserBefore(string title, string language, IVideoSettings? style, IReadOnlyList<PlanScene> scenes, PlanPart? part = null)
    {
        ArgumentNullException.ThrowIfNull(scenes);
        var c = CultureInfo.InvariantCulture;
        var video = OutputLanguages.Of(language);
        var text = new StringBuilder();
        text.Append(c, $"Video: «{Clean(title, 200)}», {scenes.Count} scenes, language {video.English} ({video.Code}): every label and text in {video.English}.\n");
        if (part is { Parts: > 1 })
        {
            // Release 4: one call per part of a long video; the part's scenes are numbered from 1, so the answer and its checks stay the same.
            text.Append(c, $"Part {part.Number} of {part.Parts}: these are scenes {part.First}-{part.Last} of the film's {part.Total}, numbered 1-{part.Count} here. ")
                .Append(part.Number == 1 ? "The film opens here" : "The film began before this part (no opening title)")
                .Append(part.Number == part.Parts ? " and ends with this part.\n" : " and goes on after it (no closing scene).\n");
        }

        var look = Styled.Looks.Effective(style);
        text.Append("Look: ").Append(Look(look)).Append('\n');
        if (look.SceneGuidance is { Length: > 0 } guidance)
        {
            text.Append("Adapt the scenes to this look: ").Append(guidance).Append('\n');
        }

        // S1 (0.1.52): the reference video's emphasis moments, by scene (not for a single scene asked again: it has no place in the whole).
        if (scenes.Count > 1 && Styled.References.PlanText(style, [.. scenes.Select(s => s.Seconds)]) is { Length: > 0 } reference)
        {
            text.Append(reference).Append('\n');
        }

        if (look.Pitfalls is { Count: > 0 } pitfalls)
        {
            text.Append("Known pitfalls of this look (avoid them): ").Append(string.Join(" ", pitfalls)).Append('\n');
        }

        foreach (var scene in scenes)
        {
            text.Append(c, $"Scene {scene.Number} ({scene.Seconds:0.#} s): ");
            text.Append(scene.ImagePrompt.Length > 0 ? "picture «" + Clean(scene.ImagePrompt, 400) + "»" : "no picture");
            text.Append("; on screen «").Append(Clean(scene.Visual, 400)).Append("»; sentences:");
            for (var i = 0; i < scene.Sentences.Count; i++)
            {
                text.Append(c, $" {i + 1}) «{Clean(scene.Sentences[i], 400)}»");
            }

            text.Append('\n');
        }

        return text.Append(c, $"Return {scenes.Count} scene plans, scene 1 to {scenes.Count}.").ToString();
    }

    private static string Look(EffectiveLook look)
    {
        if (look.ModelChooses)
        {
            return look.Words.Length > 0 ? TMConcept.Core.Text.TextClean.OneLine(look.Words, 200) : "the app's flat explainer look";
        }

        return look.Style.ImagePrompt;
    }

    private static string Clean(string text, int max) =>
        TMConcept.Core.Text.TextClean.OneLine(text, max).Replace("«", "\"", StringComparison.Ordinal).Replace("»", "\"", StringComparison.Ordinal);
}
