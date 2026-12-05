using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Render;
using TMConcept.Core.Styles;

namespace TMConcept.Storage.Database;

/// <summary>
/// Version0163 (S1, 28 Nov 2026): the profile's look and music were kept as fake rows among the step model choices (steps <c>video-look</c> and
/// <c>video-media</c>); they have their own table now and the old rows are removed, not carried over (the developer's decision: the choices
/// start again, like the template choice that became per profile). The saved templates are removed too (decision 1a of the code layout
/// report: a template is now its identity and production parts, the old flat documents are not carried over; the user makes them again). A
/// made video's frozen copy is not template data: it is carried over into the new shape (<see cref="VideoSettingsOf"/>), so a new version or a
/// fix of an old video is made as before; one that cannot be read is counted and logged, and reads as a video made before templates.
/// </summary>
internal sealed class Version0163DataStep() : MigrationDataStepBase("Version0163")
{
    /// <inheritdoc />
    protected override async Task RunCoreAsync(ConceptDbContext db, ILogger logger, CancellationToken cancellationToken)
    {
        string[] moved = ["video-look", "video-media"];
        await db.ProfileStepModels.Where(s => moved.Contains(s.Step)).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
        var templates = await db.VideoStyles.ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
        var (carried, unreadable) = await CarryVideoSettingsAsync(db, cancellationToken).ConfigureAwait(false);
        logger.LogInformation("Version0163: {Templates} saved templates removed (made again by the user); the settings of {Carried} videos carried over",
            templates, carried);
        if (unreadable > 0)
        {
            logger.LogWarning("Version0163: the settings of {Count} videos could not be read; their new versions use the defaults", unreadable);
        }
    }

    /// <summary>Carries every made video's frozen template copy (<c>style</c>, 0.1.19–0.1.62) into its frozen settings (<c>settings</c>).</summary>
    private static async Task<(int Carried, int Unreadable)> CarryVideoSettingsAsync(ConceptDbContext db, CancellationToken cancellationToken)
    {
        // Only the id and the settings are read and written (plan 0.1.93): a column a later step adds to videos (the cover, Version0193)
        // is not there yet while this step runs.
        var videos = await db.Videos.Where(v => v.SettingsJson.Contains("\"style\"")).Select(v => new { v.Id, v.SettingsJson })
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        int carried = 0, unreadable = 0;
        foreach (var video in videos)
        {
            if (VideoSettingsOf(video.SettingsJson) is { } json)
            {
                await db.Videos.Where(v => v.Id == video.Id).ExecuteUpdateAsync(s => s.SetProperty(v => v.SettingsJson, json), cancellationToken)
                    .ConfigureAwait(false);
                carried++;
            }
            else
            {
                unreadable++;
            }
        }

        return (carried, unreadable);
    }

    /// <summary>
    /// A video's stored options with its old flat template copy (<c>style</c>) as the frozen settings of 0.1.63 (<c>settings</c>): the identity
    /// and production fields become the template copy, the drawing style (the preset the model chose was written there), motion and finishing
    /// the look, the music and reference the media, the model's own style words the run. Null when the document cannot be read (left as it
    /// is). A copy written before a field existed reads as that field's old default (finishing off, no music, no reference).
    /// </summary>
    internal static string? VideoSettingsOf(string json)
    {
        try
        {
            if (JsonNode.Parse(json) is not JsonObject root || !root.TryGetPropertyValue("style", out var node))
            {
                return null;
            }

            root.Remove("style");
            if (node is JsonObject style)
            {
                var template = style.Deserialize(CoreJsonContext.Default.VideoStyle) ?? new VideoStyle();
                template.Identity = style.Deserialize(CoreJsonContext.Default.TemplateIdentity) ?? new TemplateIdentity();
                template.Production = style.Deserialize(CoreJsonContext.Default.ProductionSettings) ?? new ProductionSettings();
                var look = style.Deserialize(CoreJsonContext.Default.VideoLook) ?? new VideoLook();
                if (!style.ContainsKey("finish"))
                {
                    look.Finish = false;
                }

                var media = style.Deserialize(CoreJsonContext.Default.VideoMedia) ?? new VideoMedia();
                media.Music ??= new VideoMusic();
                var words = style["chosenStyle"] is JsonValue chosen && chosen.TryGetValue<string>(out var text) ? text : string.Empty;
                var settings = new VideoSettings { Template = template, Look = look, Media = media, Run = new RunLook { Words = words } };
                root["settings"] = JsonSerializer.SerializeToNode(settings, CoreJsonContext.Default.VideoSettings);
            }

            return root.ToJsonString();
        }
        catch (JsonException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }
}
