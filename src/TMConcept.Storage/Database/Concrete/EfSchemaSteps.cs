using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Concepts;
using TMConcept.Core.Render;
using TMConcept.Core.Settings;
using TMConcept.Core.Styles;

namespace TMConcept.Storage.Database;

/// <summary>
/// The app's schema steps: the EF Core migrations in <c>Database/Concrete/Migrations</c>, written by <c>tools/database-step.ps1</c> (never by
/// hand, never as SQL). EF Core records each applied step in the file's <c>__EFMigrationsHistory</c> table and applies one step in its own
/// transaction. A step that must give the rows that were already there a value other than its new column's default has a data step
/// (<see cref="AfterStepAsync"/>, EF Core LINQ, no SQL): it runs right after its step, on the same working copy
/// (<see cref="SchemaUpgrader"/>), so a failure leaves the file as it was.
/// </summary>
internal sealed class EfSchemaSteps : ISchemaSteps
{
    /// <summary>The one instance.</summary>
    public static EfSchemaSteps Instance { get; } = new();

    /// <inheritdoc />
    public IReadOnlyList<string> Known(ConceptDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        return db.Database.GetMigrations().ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> AppliedAsync(ConceptDbContext db, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        return (await db.Database.GetAppliedMigrationsAsync(cancellationToken).ConfigureAwait(false)).ToList();
    }

    /// <inheritdoc />
    public Task ApplyAsync(ConceptDbContext db, string step, ILogger logger, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(logger);
        return ApplyStepAsync(db, step, logger, cancellationToken);
    }

    private static async Task ApplyStepAsync(ConceptDbContext db, string step, ILogger logger, CancellationToken cancellationToken)
    {
        await db.GetService<IMigrator>().MigrateAsync(step, cancellationToken).ConfigureAwait(false);
        await AfterStepAsync(db, SchemaUpgrader.Name(step), logger, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// The data part of a step, for the rows that existed before it (none in a new file).
    /// <list type="bullet">
    /// <item>Version0118: 0.1.17 blocked every topic suggestion for good and never recorded which ones got a concept; they keep that meaning
    /// (<see cref="TopicOutcome.Picked"/>), or a topic that already has a concept would come back as "recently shown". Only the suggestions
    /// made from 0.1.18 on may come again.</item>
    /// <item>Version0163 (S1, 28 Nov 2026): the profile's look and music were kept as fake rows among the step model choices (steps
    /// <c>video-look</c> and <c>video-media</c>); they have their own table now and the old rows are removed, not carried over (the developer's
    /// decision: the choices start again, like the template choice that became per profile). The saved templates are removed too (decision 1a
    /// of the code layout report: a template is now its identity and production parts, the old flat documents are not carried over; the user
    /// makes them again). A made video's frozen copy is not template data: it is carried over into the new shape
    /// (<see cref="VideoSettingsOf"/>), so a new version or a fix of an old video is made as before; one that cannot be read is counted and
    /// logged, and reads as a video made before templates.</item>
    /// <item>Version0165 (S3, 28 Nov 2026, B11 of the code layout report): the accepted licences were three things in the settings document
    /// (a Remotion flag, a Supertonic flag, a list of models); they are one set now (<see cref="AppSettings.AcceptedLicenses"/>), and every
    /// licence the user accepted is carried into it (<see cref="AcceptedLicensesOf"/>), so nothing is asked again.</item>
    /// <item>Version0172 (0.1.72, report "concept-konu-istem-yatay" §4): the profiles' content kind and the concepts' prompt version, both new
    /// columns with an empty default (a profile keeps "taken from the channel content", an older concept has no prompt version); no data step.</item>
    /// <item>Version0173 (release 3, report "concept-konu-istem-yatay" §1-§3): the concepts' topic and concept type, both new columns with an
    /// empty default (an older concept has no known topic or type: its title still counts for the topic memory); no data step, every concept
    /// is kept.</item>
    /// </list>
    /// </summary>
    private static async Task AfterStepAsync(ConceptDbContext db, string name, ILogger logger, CancellationToken cancellationToken)
    {
        if (name == "Version0118")
        {
            await db.TopicSuggestions.ExecuteUpdateAsync(u => u.SetProperty(t => t.Outcome, TopicOutcome.Picked), cancellationToken).ConfigureAwait(false);
        }
        else if (name == "Version0163")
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
        else if (name == "Version0165")
        {
            // Tracked on purpose: the context reads without tracking by default.
            var row = await db.Settings.AsTracking().FirstOrDefaultAsync(s => s.Key == Stores.SettingsStore.Key, cancellationToken).ConfigureAwait(false);
            if (row is not null && AcceptedLicensesOf(row.Value) is { } json)
            {
                row.Value = json;
                await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                logger.LogInformation("Version0165: the accepted licences were carried into one set");
            }
            else if (row is not null)
            {
                logger.LogWarning("Version0165: the settings document could not be read; its accepted licences stay as they were");
            }
        }
    }

    /// <summary>
    /// The settings document with its accepted licences in one set (0.1.65): the models' list (<c>AcceptedModelLicenses</c>), the Remotion flag
    /// (<c>RemotionLicenseAccepted</c> → <see cref="LicenseTermKeys.Remotion"/>) and the Supertonic flag (<c>SupertonicLicenseAccepted</c> →
    /// <see cref="LicenseTermKeys.Supertonic"/>) become <c>AcceptedLicenses</c>; every other field stays as it is. Null when the document cannot
    /// be read (left as it is).
    /// </summary>
    internal static string? AcceptedLicensesOf(string json)
    {
        try
        {
            if (JsonNode.Parse(json) is not JsonObject root)
            {
                return null;
            }

            var accepted = new List<string>();
            if (root["AcceptedLicenses"] is JsonArray already)
            {
                accepted.AddRange(already.OfType<JsonValue>().Select(v => v.TryGetValue<string>(out var key) ? key : null).OfType<string>());
            }

            if (root["AcceptedModelLicenses"] is JsonArray models)
            {
                accepted.AddRange(models.OfType<JsonValue>().Select(v => v.TryGetValue<string>(out var key) ? key : null).OfType<string>());
            }

            if (root["RemotionLicenseAccepted"] is JsonValue remotion && remotion.TryGetValue<bool>(out var remotionAccepted) && remotionAccepted)
            {
                accepted.Add(LicenseTermKeys.Remotion);
            }

            if (root["SupertonicLicenseAccepted"] is JsonValue supertonic && supertonic.TryGetValue<bool>(out var supertonicAccepted) && supertonicAccepted)
            {
                accepted.Add(LicenseTermKeys.Supertonic);
            }

            root.Remove("AcceptedModelLicenses");
            root.Remove("RemotionLicenseAccepted");
            root.Remove("SupertonicLicenseAccepted");
            root["AcceptedLicenses"] = new JsonArray(accepted.Where(k => k.Length > 0).Distinct(StringComparer.Ordinal).Select(k => (JsonNode)JsonValue.Create(k)).ToArray());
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

    /// <summary>Carries every made video's frozen template copy (<c>style</c>, 0.1.19–0.1.62) into its frozen settings (<c>settings</c>).</summary>
    private static async Task<(int Carried, int Unreadable)> CarryVideoSettingsAsync(ConceptDbContext db, CancellationToken cancellationToken)
    {
        // Tracked on purpose: the context reads without tracking by default, and the changed documents are saved below.
        var videos = await db.Videos.AsTracking().Where(v => v.SettingsJson.Contains("\"style\"")).ToListAsync(cancellationToken).ConfigureAwait(false);
        int carried = 0, unreadable = 0;
        foreach (var video in videos)
        {
            if (VideoSettingsOf(video.SettingsJson) is { } json)
            {
                video.SettingsJson = json;
                carried++;
            }
            else
            {
                unreadable++;
            }
        }

        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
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
