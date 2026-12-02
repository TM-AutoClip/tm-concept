using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Settings;

namespace TMConcept.Storage.Database;

/// <summary>
/// Version0165 (S3, 28 Nov 2026, B11 of the code layout report): the accepted licences were three things in the settings document (a Remotion
/// flag, a Supertonic flag, a list of models); they are one set now (<see cref="AppSettings.AcceptedLicenses"/>), and every licence the user
/// accepted is carried into it (<see cref="AcceptedLicensesOf"/>), so nothing is asked again.
/// </summary>
internal sealed class Version0165DataStep() : MigrationDataStepBase("Version0165")
{
    /// <inheritdoc />
    protected override async Task RunCoreAsync(ConceptDbContext db, ILogger logger, CancellationToken cancellationToken)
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
}
