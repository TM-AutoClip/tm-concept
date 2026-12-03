using System.Text.Json.Nodes;

namespace TMConcept.Core.Plans;

/// <summary>
/// The strict answer format of the scene plan call (0.1.33; <see cref="IPlanPrompt.Schema"/>, and the scene fix call adds its fields to it).
/// Pure catalog data: the same JSON schema every time.
/// </summary>
public static class PlanSchema
{
    /// <summary>
    /// The answer format (strict: every field present, unused ones empty or null); <paramref name="music"/> adds each scene's music hint
    /// (0.1.45); <paramref name="piece"/> (music 4, 3 Dec 2026) the properties of the whole piece's top-level <c>music</c> object, asked after
    /// its music model's guide (null = none).
    /// </summary>
    public static JsonObject Of(bool music = false, JsonObject? piece = null)
    {
        var action = Strict(new()
        {
            ["type"] = Str(), ["from"] = Str(), ["to"] = Str(), ["via"] = Array(Str()), ["at"] = Str(), ["label"] = Str(), ["text"] = Str(),
            ["walker"] = Str(), ["dashed"] = new JsonObject { ["type"] = "boolean" }, ["country"] = Str(), ["size"] = Num(), ["fromValue"] = NullNum(),
            ["value"] = NullNum(), ["suffix"] = Str(),
        });
        var beat = Strict(new() { ["sentence"] = Int(), ["focus"] = Str(), ["zoom"] = Num(), ["ease"] = Str(), ["actions"] = Array(action) });
        var anchor = Strict(new()
        {
            ["id"] = Str(), ["label"] = Str(), ["find"] = Str(), ["lon"] = NullNum(), ["lat"] = NullNum(), ["x"] = NullNum(), ["y"] = NullNum(),
        });
        var node = Strict(new() { ["id"] = Str(), ["label"] = Str(), ["x"] = Num(), ["y"] = Num() });
        var link = Strict(new() { ["from"] = Str(), ["to"] = Str() });
        var scene = Strict(new()
        {
            ["scene"] = Int(), ["base"] = Str(), ["title"] = Str(), ["transition"] = Str(), ["region"] = Array(Num()), ["nodes"] = Array(node), ["links"] = Array(link),
            ["anchors"] = Array(anchor), ["beats"] = Array(beat),
        });
        if (music)
        {
            var hint = Strict(new()
            {
                ["mood"] = Str(), ["style"] = Str(), ["tempo"] = Str(), ["start"] = new JsonObject { ["type"] = "boolean" },
                ["end"] = new JsonObject { ["type"] = "boolean" }, ["transition"] = Str(),
            });
            ((JsonObject)scene["properties"]!)["music"] = hint;
            ((JsonArray)scene["required"]!).Add((JsonNode)JsonValue.Create("music"));
        }

        var answer = Strict(new() { ["scenes"] = Array(scene) });
        if (music && piece is { Count: > 0 })
        {
            ((JsonObject)answer["properties"]!)["music"] = new JsonObject
            {
                ["type"] = "object",
                ["properties"] = piece.DeepClone(),
                ["required"] = new JsonArray([.. piece.Select(p => (JsonNode)JsonValue.Create(p.Key)!)]),
                ["additionalProperties"] = false,
            };
            ((JsonArray)answer["required"]!).Add((JsonNode)JsonValue.Create("music"));
        }

        return answer;
    }

    private static JsonObject Strict(Dictionary<string, JsonNode> properties)
    {
        var props = new JsonObject();
        foreach (var (name, schema) in properties)
        {
            props[name] = schema;
        }

        return new JsonObject
        {
            ["type"] = "object",
            ["properties"] = props,
            ["required"] = new JsonArray(properties.Keys.Select(k => (JsonNode)JsonValue.Create(k)!).ToArray()),
            ["additionalProperties"] = false,
        };
    }

    private static JsonObject Str() => new() { ["type"] = "string" };

    private static JsonObject Int() => new() { ["type"] = "integer" };

    private static JsonObject Num() => new() { ["type"] = "number" };

    private static JsonObject NullNum() => new() { ["type"] = new JsonArray("number", "null") };

    private static JsonObject Array(JsonObject items) => new() { ["type"] = "array", ["items"] = items };
}
