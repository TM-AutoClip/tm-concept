using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;

namespace TMConcept.Core.Music;

/// <inheritdoc cref="IMusicPieceFormat" />
/// <remarks>
/// The words are the music form's own lists (<see cref="IMusicPromptVocabulary"/>: the English terms the models' documentation uses), so
/// nothing but the app's words reaches the music model through the coding model (K11), and the field names are the form's. Every detail
/// field of the form is a row of ONE table (review of music 4: the guide's names and the answer's names were two tables): its flag, its
/// English name in the model's guide (<see cref="Names"/>), and, for a field the coding model may fill, its answer name, its schema and its
/// line (a field it may not fill, the free themes, the exclusions and the voice, has no answer name). A new field is a new row here; its
/// reading is one more line in <see cref="Read"/> and <see cref="Json"/>, under the same answer name constant.
/// </remarks>
public sealed class MusicPieceFormat : IMusicPieceFormat
{
    /// <summary>The most moods asked.</summary>
    public const int MaxMoods = 3;

    /// <summary>The most instruments asked.</summary>
    public const int MaxInstruments = 4;

    /// <summary>The slowest tempo kept (beats per minute).</summary>
    public const int MinBpm = 40;

    /// <summary>The fastest tempo kept (beats per minute).</summary>
    public const int MaxBpm = 200;

    // The answer's names, used by the table, the reading and the kept answer alike.
    private const string GenreAnswer = "genre";
    private const string MoodsAnswer = "moods";
    private const string InstrumentsAnswer = "instruments";
    private const string BpmAnswer = "bpm";
    private const string KeyAnswer = "key";
    private const string StructureAnswer = "structure";

    private readonly IMusicPromptVocabulary _words;
    private readonly IReadOnlyList<(MusicPromptField Field, string Name, string Answer, JsonObject? Schema, string Line)> _rows;

    /// <summary>The format over the music form's words.</summary>
    public MusicPieceFormat(IMusicPromptVocabulary words)
    {
        ArgumentNullException.ThrowIfNull(words);
        _words = words;
        var c = CultureInfo.InvariantCulture;
        var genres = words.Genres.SelectMany(g => g.Subgenres.Prepend(g)).Select(g => g.Word);

        // In the form's order: the guide lists the fields a model reads in this order, the answer asks the writable ones in it.
        _rows =
        [
            (MusicPromptField.Themes, "themes", string.Empty, null, string.Empty),
            (MusicPromptField.Exclusions, "themes to leave out", string.Empty, null, string.Empty),
            (MusicPromptField.Genre, "genre", GenreAnswer, Text(), "one of " + string.Join(", ", genres) + " (\"\" = none fits)"),
            (MusicPromptField.Mood, "moods", MoodsAnswer, Texts(), string.Create(c, $"1 to {MaxMoods} of ") + string.Join(", ", words.Moods.Select(m => m.Word))),
            (MusicPromptField.Instruments, "instruments", InstrumentsAnswer, Texts(),
                string.Create(c, $"0 to {MaxInstruments} of ") + string.Join(", ", words.Instruments.Select(i => i.Word))),
            (MusicPromptField.Tempo, "tempo", BpmAnswer, new JsonObject { ["type"] = "integer" },
                string.Create(c, $"the tempo in beats per minute, {MinBpm} to {MaxBpm} (0 = the genre's usual tempo)")),
            (MusicPromptField.Key, "key", KeyAnswer, Text(), "one of " + string.Join(", ", words.Keys.Select(k => k.Word)) + " (\"\" = none)"),
            (MusicPromptField.Vocal, "voice", string.Empty, null, string.Empty),
            (MusicPromptField.Structure, "structure", StructureAnswer, Text(),
                "one of " + string.Join("; ", words.Structures.Select(s => "\"" + s.Word + "\"")) + " (\"\" = the model's own)"),
        ];
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Names(MusicPromptField fields) => [.. _rows.Where(r => fields.HasFlag(r.Field)).Select(r => r.Name)];

    /// <inheritdoc />
    public MusicPromptField Writable(MusicPromptField fields) => Rows(fields).Aggregate(MusicPromptField.None, (all, row) => all | row.Field);

    /// <inheritdoc />
    public string Ask(MusicPromptField fields)
    {
        var text = new StringBuilder();
        foreach (var row in Rows(fields))
        {
            text.Append("- \"").Append(row.Answer).Append("\": ").Append(row.Line).Append('\n');
        }

        return text.ToString();
    }

    /// <inheritdoc />
    public JsonObject Properties(MusicPromptField fields)
    {
        var properties = new JsonObject();
        foreach (var row in Rows(fields))
        {
            properties[row.Answer] = row.Schema?.DeepClone();
        }

        return properties;
    }

    /// <inheritdoc />
    public IMusicPiece? Read(JsonNode? node)
    {
        if (node is not JsonObject music)
        {
            return null;
        }

        var genre = _words.Genre(Word(music[GenreAnswer]));
        var family = genre is null ? null : _words.Genres.FirstOrDefault(g => g == genre || g.Subgenres.Contains(genre));

        // A subgenre without a tempo range of its own keeps its genre's (the vocabulary's rule).
        var ranged = genre is { MinBpm: > 0 } ? genre : family;
        var bpm = Number(music[BpmAnswer]) is { } number && number >= MinBpm && number <= MaxBpm ? (int?)(int)Math.Round(number) : null;
        var piece = new MusicPiece
        {
            Genre = genre?.Word ?? string.Empty,
            GenreMinBpm = ranged?.MinBpm ?? 0,
            GenreMaxBpm = ranged?.MaxBpm ?? 0,
            Moods = Known(music[MoodsAnswer], _words.Moods, MaxMoods),
            Instruments = Known(music[InstrumentsAnswer], _words.Instruments, MaxInstruments),
            Bpm = bpm,
            Key = One(music[KeyAnswer], _words.Keys),
            Structure = One(music[StructureAnswer], _words.Structures),
        };
        return piece.Empty ? null : piece;
    }

    /// <inheritdoc />
    public JsonObject Json(IMusicPiece piece)
    {
        ArgumentNullException.ThrowIfNull(piece);
        return new JsonObject
        {
            [GenreAnswer] = piece.Genre,
            [MoodsAnswer] = new JsonArray([.. piece.Moods.Select(m => (JsonNode)JsonValue.Create(m)!)]),
            [InstrumentsAnswer] = new JsonArray([.. piece.Instruments.Select(i => (JsonNode)JsonValue.Create(i)!)]),
            [BpmAnswer] = piece.Bpm ?? 0,
            [KeyAnswer] = piece.Key,
            [StructureAnswer] = piece.Structure,
        };
    }

    /// <summary>The rows of <paramref name="fields"/> the coding model may fill (those with an answer name), in the form's order.</summary>
    private IEnumerable<(MusicPromptField Field, string Name, string Answer, JsonObject? Schema, string Line)> Rows(MusicPromptField fields) =>
        _rows.Where(r => r.Answer.Length > 0 && fields.HasFlag(r.Field));

    /// <summary>
    /// A number of the answer, whatever it holds (a parsed answer's element or a value written in memory, as <see cref="Json"/> writes a kept
    /// piece: <c>TryGetValue&lt;double&gt;</c> of an in-memory whole number is false).
    /// </summary>
    private static double? Number(JsonNode? node) =>
        node is JsonValue value && value.GetValueKind() == System.Text.Json.JsonValueKind.Number
            ? double.Parse(value.ToJsonString(), NumberStyles.Float, CultureInfo.InvariantCulture)
            : null;

    private static string Word(JsonNode? node) => node is JsonValue value && value.TryGetValue<string>(out var text) ? text.Trim() : string.Empty;

    /// <summary>The vocabulary's spelling of a word the answer gave (any case); empty when it is not one of <paramref name="known"/>.</summary>
    private static string One(JsonNode? node, IReadOnlyList<IMusicWord> known)
    {
        var word = Word(node);
        return known.FirstOrDefault(k => string.Equals(k.Word, word, StringComparison.OrdinalIgnoreCase))?.Word ?? string.Empty;
    }

    /// <summary>The known words of an answer's list, in its order, each once, at most <paramref name="max"/>.</summary>
    private static List<string> Known(JsonNode? node, IReadOnlyList<IMusicWord> known, int max) =>
        node is JsonArray items
            ? [.. items.Select(i => One(i, known)).Where(w => w.Length > 0).Distinct(StringComparer.Ordinal).Take(max)]
            : [];

    private static JsonObject Text() => new() { ["type"] = "string" };

    private static JsonObject Texts() => new() { ["type"] = "array", ["items"] = new JsonObject { ["type"] = "string" } };
}
