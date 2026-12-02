namespace TMConcept.Core.Plans;

/// <summary>The video's line: title, scene count and language (every label and text in it).</summary>
public sealed class PlanUserVideoSection : PlanUserSectionBase
{
    /// <inheritdoc />
    public override int Order => 10;

    /// <inheritdoc />
    protected override string Write(PlanUserContext context)
    {
        var video = Profiles.OutputLanguages.Of(context.Language);
        return string.Create(C,
            $"Video: «{Clean(context.Title, 200)}», {context.Scenes.Count} scenes, language {video.English} ({video.Code}): every label and text in {video.English}.\n");
    }
}
