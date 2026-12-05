using System.Globalization;
using System.Text.Json.Nodes;
using TMConcept.Core.Chat;
using TMConcept.Core.Images;
using TMConcept.Core.Models;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Covers;

/// <summary>
/// The part of a cover writer that does not depend on how the model is called (plan 0.1.93): the prompt, the answer's schema, reading and
/// checking the answer, one repair with the problems named. The program, not the model, guarantees what it can: the picture's prompt always
/// ends with <see cref="NoText"/> (added when the model left it out). What only the model can fix (a hook longer than
/// <see cref="HookWordsMax"/> words, a hook that only repeats the title, an unknown band, the hook over the subject) is asked again once;
/// still wrong = <see cref="CoverException"/>. The prompt is <see cref="ICoverPrompt"/>; a subclass only sends it (<see cref="AskAsync"/>).
/// </summary>
public abstract class CoverWriterBase(ICoverPrompt prompt) : ICoverWriter
{
    /// <summary>The most words of the hook.</summary>
    public const int HookWordsMax = 4;

    /// <summary>The end of every cover picture prompt: the image model draws no letters (the program writes them).</summary>
    public const string NoText = "no text";

    /// <summary>The answer's field names.</summary>
    public const string HookKey = "hook";

    /// <inheritdoc cref="HookKey" />
    public const string PromptKey = "image_prompt";

    /// <inheritdoc cref="HookKey" />
    public const string LayoutKey = "layout";

    /// <inheritdoc cref="HookKey" />
    public const string RiskKey = "risk_zone";

    /// <summary>The prompt the writer sends (<see cref="ICoverPrompt"/>; the cost estimate counts the same one).</summary>
    protected ICoverPrompt Prompt { get; } = prompt ?? throw new ArgumentNullException(nameof(prompt));

    /// <inheritdoc />
    public async Task<CoverText> WriteAsync(CoverBrief brief, ResolvedModel model, IVideoStepProgress steps, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(brief);
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(steps);
        var (text, problems) = Read(await AskAsync(brief, model, Prompt.User(brief, []), steps, cancellationToken).ConfigureAwait(false), brief);
        if (problems.Count == 0)
        {
            return text!;
        }

        (text, problems) = Read(await AskAsync(brief, model, Prompt.User(brief, problems), steps, cancellationToken).ConfigureAwait(false), brief);
        return problems.Count == 0
            ? text!
            : throw new CoverException("The cover text stayed unusable after one repair: " + string.Join("; ", problems));
    }

    /// <summary>The answer's JSON schema.</summary>
    public static JsonObject Schema()
    {
        static JsonObject Text() => new() { ["type"] = "string" };
        static JsonObject Zone() => new() { ["type"] = "string", ["enum"] = new JsonArray([.. Enum.GetNames<TextZone>().Select(n => (JsonNode)n.ToLowerInvariant())]) };
        return new JsonObject
        {
            ["type"] = "object",
            ["properties"] = new JsonObject { [HookKey] = Text(), [PromptKey] = Text(), [LayoutKey] = Zone(), [RiskKey] = Zone() },
            ["required"] = new JsonArray(HookKey, PromptKey, LayoutKey, RiskKey),
            ["additionalProperties"] = false,
        };
    }

    /// <summary>
    /// The cover text of <paramref name="answer"/> and what is wrong with it (empty = usable). The picture prompt gets <see cref="NoText"/>
    /// at its end when it lacks it.
    /// </summary>
    public static (CoverText? Text, IReadOnlyList<string> Problems) Read(string? answer, CoverBrief brief)
    {
        ArgumentNullException.ThrowIfNull(brief);
        var node = ModelJson.TryParseObject(answer);
        if (node is null)
        {
            return (null, ["the answer was not a JSON object"]);
        }

        var problems = new List<string>();
        var hook = string.Join(' ', Field(node, HookKey).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        var prompt = Field(node, PromptKey);
        var words = hook.Length == 0 ? 0 : hook.Split(' ').Length;
        if (words == 0)
        {
            problems.Add("the hook is empty");
        }
        else if (words > HookWordsMax)
        {
            problems.Add(string.Create(CultureInfo.InvariantCulture, $"the hook has {words} words, at most {HookWordsMax} are allowed"));
        }

        if (words > 0 && Repeats(hook, brief.Title, brief.Language))
        {
            problems.Add("the hook only repeats words of the title");
        }

        if (prompt.Length == 0)
        {
            problems.Add("the image prompt is empty");
        }

        var layout = Zone(node, LayoutKey, problems);
        var risk = Zone(node, RiskKey, problems);
        if (layout is { } l && risk is { } r && l == r)
        {
            problems.Add("layout and risk_zone are the same band: the hook would cover the subject");
        }

        return problems.Count > 0 ? (null, problems) : (new CoverText(hook, WithNoText(prompt), layout!.Value, risk!.Value), problems);
    }

    /// <summary><paramref name="prompt"/> ending with <see cref="NoText"/> (added after a comma when it is not already its end).</summary>
    public static string WithNoText(string prompt)
    {
        ArgumentNullException.ThrowIfNull(prompt);
        var trimmed = prompt.Trim().TrimEnd('.', ',', ';', ' ');
        return trimmed.EndsWith(NoText, StringComparison.OrdinalIgnoreCase) ? trimmed : trimmed + ", " + NoText;
    }

    /// <summary>
    /// Whether every word of <paramref name="hook"/> is a word of <paramref name="title"/> (compared in the video's language, so Turkish
    /// "IŞIK" and "ışık" are the same word).
    /// </summary>
    public static bool Repeats(string hook, string title, string language)
    {
        ArgumentNullException.ThrowIfNull(hook);
        ArgumentNullException.ThrowIfNull(title);
        var culture = Culture(language);
        var titleWords = Words(title, culture).ToHashSet(StringComparer.Ordinal);
        var hookWords = Words(hook, culture).ToList();
        return hookWords.Count > 0 && hookWords.All(titleWords.Contains);
    }

    /// <summary>Sends <paramref name="user"/> with <see cref="ICoverPrompt.System"/> and <see cref="Schema"/>; the answer's text. What it paid goes to <paramref name="steps"/>.</summary>
    protected abstract Task<string> AskAsync(CoverBrief brief, ResolvedModel model, string user, IVideoStepProgress steps, CancellationToken cancellationToken);

    private static IEnumerable<string> Words(string text, CultureInfo culture) =>
        new string([.. text.Select(c => char.IsLetterOrDigit(c) ? c : ' ')]).Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(w => w.ToLower(culture));

    private static CultureInfo Culture(string language)
    {
        try
        {
            return string.IsNullOrWhiteSpace(language) ? CultureInfo.InvariantCulture : CultureInfo.GetCultureInfo(language);
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.InvariantCulture;
        }
    }

    private static string Field(JsonObject node, string key) =>
        node[key] is JsonValue value && value.TryGetValue<string>(out var text) ? text.Trim() : string.Empty;

    private static TextZone? Zone(JsonObject node, string key, List<string> problems)
    {
        var value = Field(node, key);
        if (Enum.TryParse<TextZone>(value, ignoreCase: true, out var zone) && Enum.IsDefined(zone) && !int.TryParse(value, CultureInfo.InvariantCulture, out _))
        {
            return zone;
        }

        problems.Add($"{key} must be top, center or bottom");
        return null;
    }
}
