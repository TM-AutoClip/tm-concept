using System.Globalization;
using System.Text;

namespace TMConcept.Core.Music;

/// <inheritdoc cref="IMusicModelGuide" />
/// <remarks>
/// The lines: the prompt's languages, its layout (<see cref="IMusicModel.PromptLayout"/>), the details it reads (<see cref="IMusicAbilities.Fields"/>
/// by the names of the one field table, <see cref="IMusicPieceFormat.Names"/>; the negative prompt with its recommended text), singing (the
/// caller's decision, <see cref="IMusicProducer.Sung"/>: instrumental, or sung in its languages with the model's own tags), the length (its
/// longest run, how its length comes about, and what the length planner makes of the longest video, <see cref="IMusicLengthPlanner"/>: one
/// piece looped, or its runs joined and looped past what they reach) and its settings with the value in use next to the recommended one (the
/// user's, from the "Model ayarları" panel; the coding model does not set them, it knows them). English, as every prompt of the video
/// pipeline. Review of music 4: the languages are the ISO 639-1 codes the model declares, as they are (the coding model reads them; naming a
/// language stays with the prompt styles, no helper is shared across), and no rule is worked out here from the model's flags: singing comes
/// from the caller, the length from the planner.
/// </remarks>
public sealed class MusicModelGuide(IMusicPieceFormat pieces, IMusicLengthPlanner lengths) : IMusicModelGuide
{
    /// <summary>How a model's length comes about, one row per kind (a new kind is a new row).</summary>
    private static readonly IReadOnlyDictionary<MusicLengthKind, string> Kinds = new Dictionary<MusicLengthKind, string>
    {
        [MusicLengthKind.Asked] = "made at the asked length",
        [MusicLengthKind.Fixed] = "always that length",
        [MusicLengthKind.Own] = "its own length, from the song's structure",
    };

    /// <inheritdoc />
    public string Write(IMusicModel model, IMusicSettingValues values, bool sung)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(values);
        var c = CultureInfo.InvariantCulture;
        var abilities = model.Abilities;
        var text = new StringBuilder();
        text.Append("Music model: ").Append(model.Name).Append(". It makes the piece after this call from what you describe; the app writes its prompt.\n");
        text.Append("- Prompt language: ").Append(Languages(abilities.PromptLanguages)).Append(".\n");
        text.Append("- Prompt layout: ").Append(model.PromptLayout).Append(".\n");
        text.Append("- It reads: ").Append(Reads(abilities)).Append(".\n");
        text.Append("- Singing: ").Append(Singing(abilities, sung)).Append(".\n");
        text.Append(c, $"- Length: up to {abilities.MaxSeconds} s in one run, ").Append(Kinds[abilities.Length]).Append("; ").Append(Longer(abilities, sung)).Append(".\n");
        text.Append("- Settings (the user's, passed as they are): ").Append(Settings(model.Settings, values)).Append(".\n");
        return text.ToString();
    }

    /// <summary>The ISO 639-1 codes of the languages (any when there is no limit).</summary>
    private static string Languages(IReadOnlyList<string> codes) =>
        codes.Count == 0 ? "any language" : string.Join(", ", codes) + (codes.Count == 1 ? " only" : string.Empty) + " (ISO 639-1)";

    /// <summary>The detail fields it reads and its negative prompt.</summary>
    private string Reads(IMusicAbilities abilities)
    {
        var read = pieces.Names(abilities.Fields).ToList();
        if (abilities.NegativePrompt)
        {
            read.Add(abilities.RecommendedNegative.Length > 0 ? "a negative prompt (recommended: \"" + abilities.RecommendedNegative + "\")" : "a negative prompt");
        }

        return read.Count == 0 ? "only a short description" : string.Join(", ", read);
    }

    /// <summary>The piece is instrumental, or it is sung: in which languages and with which tags.</summary>
    private static string Singing(IMusicAbilities abilities, bool sung)
    {
        if (!sung)
        {
            return "instrumental, no singing";
        }

        var sings = new StringBuilder("the piece is sung in ").Append(Languages(abilities.LyricLanguages));
        if (abilities.LyricTags.Count > 0)
        {
            sings.Append(", section tags ").Append(string.Join(" ", abilities.LyricTags.Select(t => t.Written)));
        }

        return sings.ToString();
    }

    /// <summary>
    /// What a longer video gets, as the length planner plans the longest video (<see cref="MusicGenerationRules.MaxSeconds"/>): a sung piece
    /// or a model whose pieces are not joined is one piece the video loops; otherwise up to the planned count of runs joined by cross-fades,
    /// and a video longer than they reach (at most <see cref="MusicGenerationRules.MaxPieces"/> runs) loops the joined piece.
    /// </summary>
    private string Longer(IMusicAbilities abilities, bool sung)
    {
        var c = CultureInfo.InvariantCulture;
        var plan = lengths.Plan(abilities, MusicGenerationRules.MaxSeconds, sung);
        if (!plan.Joins)
        {
            return "one piece, a longer video loops it";
        }

        if (plan.Pieces.Count == 1)
        {
            return "one run covers any video";
        }

        var joined = string.Create(c, $"a longer video gets up to {plan.Pieces.Count} runs joined by short cross-fades");
        return plan.Seconds < MusicGenerationRules.MaxSeconds ? joined + string.Create(c, $", a video longer than {plan.Seconds} s loops the joined piece") : joined;
    }

    /// <summary>Each setting with the value in use and the recommended one ("auto" for an empty choice).</summary>
    private static string Settings(IReadOnlyList<IMusicSetting> settings, IMusicSettingValues values) =>
        settings.Count == 0
            ? "none"
            : string.Join(", ", settings.Select(s => Name(s) + " " + Shown(values.Of(s)) + " (recommended " + Shown(s.Recommended) + ")"));

    /// <summary>A setting's English name: the last part of its text key (<c>music.setting.top_k</c> = "top k").</summary>
    private static string Name(IMusicSetting setting) => setting.TextKey[(setting.TextKey.LastIndexOf('.') + 1)..].Replace('_', ' ');

    private static string Shown(string value) => value.Length == 0 ? "auto" : value;
}
