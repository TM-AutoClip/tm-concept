using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Profiles;
using TMConcept.Core.Styles;

namespace TMConcept.Storage.Database;

/// <summary>
/// Version0192 (music 3, 3 Dec 2026; TODO "video sayfası müziği" (4)): the background music's document changed its shape — the local and the
/// online generated music are one source (<see cref="MusicSource.Generate"/>; the online one's number 3 is carried to it with its model), the
/// ducking is a share of the level (<see cref="VideoMusic.DuckPercent"/>, 0–100 %) instead of dB, and "without words" lives in the prompt form
/// (<see cref="VideoMusic.Form"/>; it could not be changed before, so the new form's default, instrumental, is what it was). Every profile's
/// music choice and every made video's frozen copy is carried into the new shape (<see cref="MusicOf"/>), so nothing is chosen again and a new
/// version of an old video is mixed as before (−12 dB = 75 %). A document that cannot be read is counted, logged and left as it is (it reads
/// as no music, as any damaged choice does).
/// </summary>
internal sealed class Version0192DataStep() : MigrationDataStepBase("Version0192")
{
    /// <inheritdoc />
    protected override async Task RunCoreAsync(ConceptDbContext db, ILogger logger, CancellationToken cancellationToken)
    {
        // Only the columns this step knows are read and written (plan 0.1.92 review): the step runs on the schema of its own version, so a
        // column a later step adds to profile_choices (the direction, Version0192Direction) is not there yet while it runs.
        var choices = await db.ProfileChoices.Where(c => c.Kind == ProfileChoiceKind.Media).Select(c => new { c.ProfileId, c.Json })
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        int carried = 0, unreadable = 0;
        foreach (var choice in choices)
        {
            if (Carry(choice.Json, root => root["music"]) is { } json)
            {
                var profileId = choice.ProfileId;
                await db.ProfileChoices.Where(c => c.ProfileId == profileId && c.Kind == ProfileChoiceKind.Media)
                    .ExecuteUpdateAsync(s => s.SetProperty(c => c.Json, json), cancellationToken).ConfigureAwait(false);
                carried++;
            }
            else
            {
                unreadable++;
            }
        }

        // Only the id and the settings are read and written (plan 0.1.93): a column a later step adds to videos (the cover, Version0193)
        // is not there yet while this step runs.
        var videos = await db.Videos.Where(v => v.SettingsJson.Contains("\"duckDb\"")).Select(v => new { v.Id, v.SettingsJson })
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        int frozen = 0;
        foreach (var video in videos)
        {
            if (Carry(video.SettingsJson, root => root["settings"]?["media"]?["music"]) is { } json)
            {
                await db.Videos.Where(v => v.Id == video.Id).ExecuteUpdateAsync(s => s.SetProperty(v => v.SettingsJson, json), cancellationToken)
                    .ConfigureAwait(false);
                frozen++;
            }
            else
            {
                unreadable++;
            }
        }

        logger.LogInformation("Version0192: the music choices of {Choices} profiles and the frozen music of {Videos} videos carried into the new shape",
            carried, frozen);
        if (unreadable > 0)
        {
            logger.LogWarning("Version0192: {Count} music documents could not be read; they are left as they were", unreadable);
        }
    }

    /// <summary>
    /// One background music document in the shape of music 3, changed in place: the source 3 (online generated music) becomes 2 (generated
    /// music of the one list), the ducking in dB (<c>duckDb</c>, 0 or below) becomes its share of the level in whole percent
    /// (<c>duckPercent</c> = (1 − 10^(dB/20)) × 100; −12 dB → 75, 0 dB → 0), the old <c>instrumental</c> flag goes (the form's default is
    /// instrumental). A document already in the new shape is left as it is.
    /// </summary>
    internal static void MusicOf(JsonObject music)
    {
        ArgumentNullException.ThrowIfNull(music);
        if (music["source"] is JsonValue source && source.TryGetValue<int>(out var number) && number == 3)
        {
            music["source"] = (int)MusicSource.Generate;
        }

        if (music["duckDb"] is JsonValue duck && duck.TryGetValue<double>(out var db))
        {
            var share = double.IsFinite(db) ? (1 - Math.Pow(10, Math.Min(0, db) / 20)) * 100 : MusicMixDefaults.DuckPercent;
            music["duckPercent"] = Math.Round(Math.Clamp(share, 0, MusicMixDefaults.MaxDuckPercent), 0, MidpointRounding.AwayFromZero);
        }

        music.Remove("duckDb");
        music.Remove("instrumental");
    }

    /// <summary>
    /// <paramref name="json"/> with the music document <paramref name="find"/> points at carried (<see cref="MusicOf"/>); the document as it is
    /// when it has no music; null when it cannot be read.
    /// </summary>
    internal static string? Carry(string json, Func<JsonObject, JsonNode?> find)
    {
        ArgumentNullException.ThrowIfNull(find);
        try
        {
            if (JsonNode.Parse(json) is not JsonObject root)
            {
                return null;
            }

            if (find(root) is JsonObject music)
            {
                MusicOf(music);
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
        catch (FormatException)
        {
            return null;
        }
    }
}
