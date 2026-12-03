using Shouldly;
using TMConcept.Core.Chat;
using TMConcept.Core.Images;

namespace TMConcept.Tests.Core;

/// <summary>Tolerant reading of model answers that must be JSON (weak local models: thinking, fences, prose, small mistakes).</summary>
public sealed class ModelJsonTests
{
    [Theory]
    [InlineData("{\"topics\":[\"a\",\"b\"]}")]
    [InlineData("<think>Let me think {about} it.</think>\n{\"topics\":[\"a\",\"b\"]}")]
    [InlineData("<thinking>x</thinking>```json\n{\"topics\":[\"a\",\"b\"]}\n```\nHope this helps!")]
    [InlineData("Sure! Here you go: {\"topics\":[\"a\",\"b\"]} Let me know if you want more {topics}.")]
    [InlineData("{\"topics\":[\"a\",\"b\",],}")]
    [InlineData("{\"topics\":[\"a\", // first\n\"b\"]}")]
    [InlineData("{\u201Ctopics\u201D: [\u201Ca\u201D, \u201Cb\u201D]}")]
    [InlineData("Here are 2 topics [as JSON]: {\"scope\":\"x\",\"topics\":[\"a\",\"b\"]}")]
    [InlineData("Step [1] done. {\"topics\":[\"a\",\"b\"]}")]
    [InlineData("Step {one} and [two] done:\n{\"topics\":[\"a\",\"b\"]}")]
    public void TheJsonIsFoundAndRead(string answer)
    {
        var json = ModelJson.TryParseObject(answer);

        json.ShouldNotBeNull();
        json["topics"]!.AsArray().Select(t => t!.GetValue<string>()).ShouldBe(["a", "b"]);
    }

    [Fact]
    public void BracketsInTheProseDoNotHideTheAnswer()
    {
        ModelJson.TryParse("Step [1] done. {\"topics\":[\"a\"]}").ShouldBeOfType<System.Text.Json.Nodes.JsonObject>("an object after a small array in the prose");
        ModelJson.TryParse("Here: [{\"a\": 1}, {\"a\": 2}]")!.AsArray().Count.ShouldBe(2, "a bare list of objects stays the list");
        ModelJson.TryParse("[\"a\", \"b\"] and nothing else").ShouldBeOfType<System.Text.Json.Nodes.JsonArray>();
        ModelJson.TryParse("Step [1] done. {\"topics\": [\"a\", \"b").ShouldBeNull("the answer after the prose was cut");
        ModelJson.IsComplete("Step [1] done. {\"topics\": [\"a\", \"b").ShouldBeFalse();
        ModelJson.IsComplete("Step [1] done. {\"topics\": [\"a\"]}").ShouldBeTrue();
    }

    [Fact]
    public void RawLineBreaksInsideStringsAreRepaired()
    {
        var json = ModelJson.TryParseObject("{\"content\": \"line one\nline two\ttabbed\"}");

        json!["content"]!.GetValue<string>().ShouldBe("line one\nline two\ttabbed");
    }

    [Fact]
    public void BracesInsideStringsDoNotEndTheJson()
    {
        ModelJson.Extract("x {\"a\": \"} and ] and \\\" quote\"} tail").ShouldBe("{\"a\": \"} and ] and \\\" quote\"}");
        ModelJson.Extract("[1, [2, 3]] and nothing else").ShouldBe("[1, [2, 3]]", "a bare array counts too");
        ModelJson.Extract("[1, [2, 3]] and {\"b\": 1}").ShouldBe("{\"b\": 1}", "an object after an array in the prose is the answer (\"Step [1] done. {...}\")");
    }

    [Fact]
    public void ACutAnswerIsNotComplete()
    {
        ModelJson.IsComplete("{\"prompts\": [\"a\", \"b").ShouldBeFalse();
        ModelJson.IsComplete("ok {\"prompts\": [\"a\"]} done").ShouldBeTrue();
        ModelJson.TryParse("{\"prompts\": [\"a\", \"b").ShouldBeNull();
        ModelJson.StringItems("{\"prompts\": [\"a\", \"b \\\"c\\\"\", \"cut", "prompts").ShouldBe(["a", "b \"c\""]);
    }

    [Fact]
    public void NothingReadableGivesNull()
    {
        ModelJson.TryParse(null).ShouldBeNull();
        ModelJson.TryParse("I cannot help with that.").ShouldBeNull();
        ModelJson.TryParse("<think>{\"topics\": [\"only thinking\"]} and the answer was cut").ShouldBeNull("an unclosed thinking block is not the answer");
        ModelJson.TryParse("{\"topics\": [\"a\" \"b\"]}").ShouldBeNull("a missing comma is not guessed");
    }

    [Fact]
    public void ImagePromptsSurviveTextAfterTheJson()
    {
        // 0.1.16 read from the first brace to the END of the answer: one sentence after the JSON lost every prompt.
        var items = new ImagePromptBuilder(Styled.DrawStyleCatalog, Styled.MusicPieces).Read(
            "{\"prompts\": [{\"scene\": 1, \"prompt\": \"old map of Byzantium\"}, {\"scene\": 2, \"prompt\": \"a dromon at sea\"}]}\nThese prompts follow the rules.");

        new ImagePromptBuilder(Styled.DrawStyleCatalog, Styled.MusicPieces).Prompts(items, 2).ShouldBe(["old map of Byzantium", "a dromon at sea"]);
    }

    [Fact]
    public void ACutPromptAnswerKeepsThePromptsBeforeTheCutAndTheCheckNamesTheRest()
    {
        var items = new ImagePromptBuilder(Styled.DrawStyleCatalog, Styled.MusicPieces).Read("```json\n{\"prompts\": [{\"scene\": 1, \"prompt\": \"old \\\"map\\\"\"}, {\"scene\": 2, \"prompt\": \"a dromon\"}, {\"scene\": 3, \"prompt\": \"the walls of");

        items.ShouldBe([new ImagePromptItem(1, "old \"map\""), new ImagePromptItem(2, "a dromon")]);
        new ImagePromptBuilder(Styled.DrawStyleCatalog, Styled.MusicPieces).Check(items, 3).ShouldBe(["2 prompts for 3 scenes", "scene 3 has no prompt"], "the cut third prompt goes to the one repair");
        new ImagePromptBuilder(Styled.DrawStyleCatalog, Styled.MusicPieces).Read("no json at all").ShouldBeEmpty();
    }
}