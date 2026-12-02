using System.Text;

namespace TMConcept.Core.Plans;

/// <summary>One line per scene: its length, its picture (or none), what is on screen and its sentences, numbered.</summary>
public sealed class PlanUserScenesSection : PlanUserSectionBase
{
    /// <inheritdoc />
    public override int Order => 60;

    /// <inheritdoc />
    protected override string Write(PlanUserContext context)
    {
        var text = new StringBuilder();
        foreach (var scene in context.Scenes)
        {
            text.Append(C, $"Scene {scene.Number} ({scene.Seconds:0.#} s): ");
            text.Append(scene.ImagePrompt.Length > 0 ? "picture «" + Clean(scene.ImagePrompt, 400) + "»" : "no picture");
            text.Append("; on screen «").Append(Clean(scene.Visual, 400)).Append("»; sentences:");
            for (var i = 0; i < scene.Sentences.Count; i++)
            {
                text.Append(C, $" {i + 1}) «{Clean(scene.Sentences[i], 400)}»");
            }

            text.Append('\n');
        }

        return text.ToString();
    }
}
