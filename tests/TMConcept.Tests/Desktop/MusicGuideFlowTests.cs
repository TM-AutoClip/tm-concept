using System.Diagnostics;
using Avalonia.Headless.XUnit;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using TMConcept.Core.Chat;
using TMConcept.Core.Concepts;
using TMConcept.Core.Images;
using TMConcept.Core.Keys;
using TMConcept.Core.Models;
using TMConcept.Core.Music;
using TMConcept.Core.Paths;
using TMConcept.Core.Profiles;
using TMConcept.Core.Render;
using TMConcept.Core.Scenes;
using TMConcept.Core.Videos;
using TMConcept.Tests.Providers;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// Review of music 4 (3 Dec 2026): the music model's guide reaches the code model's calls through the app's own services, not only through
/// prompts built by hand: the drawn video's plan (<see cref="IDrawnRenderer"/>, the draft of a previewed plan and the plan of the video) hands
/// the prepared music's guide to the scene planner, whose call carries it and the piece's schema; the image prompt call of a video the app does
/// not draw (<see cref="ISceneImageMaker"/>) asks the piece in its schema, keeps it in <c>music.json</c> with the prompts, and a second attempt
/// with the kept prompts reads the piece back without a call. Fake code model, nothing paid.
/// </summary>
public sealed class MusicGuideFlowTests
{
    private static readonly MusicGuide Guide = new("Music model: Fake Music. GUIDE\n", "- \"genre\": ASK\n", MusicPromptField.Genre | MusicPromptField.Tempo);

    private static readonly ResolvedModel Code = new(new CatalogModel { Provider = "anthropic", Id = "test-model", Name = "test-model" },
        new ApiKey { Provider = "anthropic", Label = "k", Secret = "fake-test-key-flow-0123" }, string.Empty);

    [AvaloniaFact]
    public async Task TheDrawnVideosDraftedPlanCarriesThePreparedGuideAndKeepsThePiece()
    {
        var chat = new FakeChat();
        for (var i = 0; i < 2; i++)
        {
            chat.Answer(_ => Answer(ScenePlans(withPiece: true)));
        }

        using var h = new DesktopHarness(s => s.AddSingleton<IChatClientFactory>(chat));
        await FirstRunTests.CreateAsync(h);
        var input = Input();

        var answer = await h.Get<IDrawnRenderer>().DraftPlanAsync(Code, new VideoOptions(), input, Work(h), Guid.NewGuid(), Steps(), Context(), null,
            string.Empty, TestContext.Current.CancellationToken);

        Sent(chat.Requests[0]);
        answer.ShouldContain("\"genre\": \"cinematic\"", Case.Sensitive, "the kept answer holds the piece for a planned-again preview");
        var piece = input.Scenes[0].Plan.ShouldNotBeNull().Music.ShouldNotBeNull().Piece.ShouldNotBeNull("the piece is on the first scene");
        (piece.Genre, piece.Bpm).ShouldBe(("cinematic", (int?)90));
    }

    [AvaloniaFact]
    public async Task TheDrawnVideosPlanCallCarriesThePreparedGuide()
    {
        // The fake code model has no answer: the video stops at its plan call, and what that call was sent is what is checked.
        var chat = new FakeChat();
        using var h = new DesktopHarness(s => s.AddSingleton<IChatClientFactory>(chat));
        await FirstRunTests.CreateAsync(h);

        await Should.ThrowAsync<InvalidOperationException>(() => h.Get<IDrawnRenderer>().DrawAsync(new VideoPageTests.FakeEngine(), Code, new VideoOptions(),
            Input(), Work(h), Guid.NewGuid(), Steps(), Context(), TestContext.Current.CancellationToken));

        Sent(chat.Requests.ShouldHaveSingleItem());
    }

    [AvaloniaFact]
    public async Task TheImagePromptCallOfAVideoTheAppDoesNotDrawAsksThePieceAndARetryReadsItBack()
    {
        var chat = new FakeChat().Answer(_ => Answer("""
            {"prompts": [{"scene": 1, "prompt": "a castle at dawn"}, {"scene": 2, "prompt": "a ship at sea"}],
             "music": {"mood": "epic", "style": "cinematic", "tempo": "fast", "genre": "synthwave", "bpm": 96}}
            """));
        using var h = new DesktopHarness(s => s.AddSingleton<IChatClientFactory>(chat));
        await FirstRunTests.CreateAsync(h);
        var maker = h.Get<ISceneImageMaker>();
        var image = h.Services.GetServices<IImageEngine>().First().Code;
        var profile = new Profile { Name = "Byzantium", ConceptText = "x" };
        var concept = new Concept { ProfileId = profile.Id, Title = "Greek fire", Summary = "s", Content = "c", Language = "en" };
        var job = new VideoJob(concept, profile, new VideoOptions(), Code);
        var work = Work(h);
        VideoRun Run() => new(job, new VideoPageTests.FakeEngine(), Guid.NewGuid(), work, new VideoStepChoices(null, null, null), Steps(), Stopwatch.StartNew())
        {
            ImageModel = new ResolvedModel(new CatalogModel { Provider = image, Id = "test-image", Name = "test-image" }, new ApiKey { Secret = "fake-test-key-image-0123" },
                string.Empty),
            Written = [new Scene(1, "a castle", "The castle stood."), new Scene(2, "a ship", "A ship came.")],
            Width = 1080,
            Height = 1920,
            Music = Prepared(),
        };

        var first = Run();
        var set = await maker.PlanAsync(first, TestContext.Current.CancellationToken);

        var sent = chat.Requests.ShouldHaveSingleItem();
        sent.User.ShouldContain(Guide.Text + "In \"music\" also describe the whole piece in these words only");
        sent.User.ShouldContain(Guide.Ask);
        var music = sent.Schema.ShouldNotBeNull()["properties"]!["music"].ShouldNotBeNull();
        music["required"]!.ToJsonString().ShouldBe("""["mood","style","tempo","genre","bpm"]""");
        first.MusicHint.ShouldNotBeNull().Piece.ShouldNotBeNull().Genre.ShouldBe("synthwave");
        var kept = await File.ReadAllTextAsync(Path.Combine(set.Cache, "music.json"), TestContext.Current.CancellationToken);
        kept.ShouldContain("\"genre\":\"synthwave\"", Case.Sensitive, "the piece is kept with the prompts");

        // A second attempt reuses the kept prompts (no call: the fake model has no answer left) and reads the piece back.
        var again = Run();
        await maker.PlanAsync(again, TestContext.Current.CancellationToken);
        chat.Requests.Count.ShouldBe(1);
        var piece = again.MusicHint.ShouldNotBeNull().Piece.ShouldNotBeNull("a retry reuses what the paid call chose");
        (piece.Genre, piece.Bpm).ShouldBe(("synthwave", (int?)96));
    }

    /// <summary>What the scene planner's call carries with the prepared guide: the guide and its lines, and the required top-level piece.</summary>
    private static void Sent(ChatRequest sent)
    {
        sent.System.ShouldContain("Music: the video has background music made for it by a music model.");
        sent.System.ShouldContain(Guide.Text + "Also describe the whole piece once in the top-level \"music\" object");
        sent.System.ShouldContain(Guide.Ask);
        var schema = sent.Schema.ShouldNotBeNull();
        schema["required"]!.ToJsonString().ShouldBe("""["scenes","music"]""");
        schema["properties"]!["music"]!["properties"]!.ToJsonString().ShouldBe("""{"genre":{"type":"string"},"bpm":{"type":"integer"}}""");
    }

    /// <summary>Generated music as it is prepared: chosen after the narration, with its model's guide.</summary>
    private static PreparedMusic Prepared() => new(string.Empty, 0, new AssetEntry { Kind = AssetKinds.Music }) { Automatic = true, Guide = Guide };

    private static PlanContext Context() => new() { Music = Prepared(), TargetSeconds = 12 };

    private static ChatResponse Answer(string text) => new(text, new ChatUsage(100, 0, 0, 100), null, "end_turn", "r");

    private static string ScenePlans(bool withPiece) =>
        """{"scenes":[""" + string.Join(",", Enumerable.Range(1, 2).Select(n =>
            $$$"""{"scene":{{{n}}},"base":"title","title":"Part {{{n}}}","region":[],"nodes":[],"links":[],"anchors":[],"beats":[],"music":{"mood":"epic","style":"cinematic","tempo":"fast","start":{{{(n == 1 ? "true" : "false")}}},"end":{{{(n == 2 ? "true" : "false")}}},"transition":""}}"""))
        + "]" + (withPiece ? """, "music": {"genre": "cinematic", "bpm": 90}""" : string.Empty) + "}";

    private static VideoStepProgress Steps() => new([(VideoStepKind.Code, 1), (VideoStepKind.Images, 1)], null);

    private static string Work(DesktopHarness h)
    {
        var work = Path.Combine(h.Get<IAppPaths>().DataDirectory, "guide-work-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(work);
        return work;
    }

    private static RenderInput Input() => new()
    {
        Width = 1080, Height = 1920, DurationSeconds = 12, Language = "en", Title = "Greek fire",
        Scenes =
        [
            new RenderScene { Number = 1, StartSeconds = 0, DurationSeconds = 6, Visual = "a castle", Caption = "The castle stood." },
            new RenderScene { Number = 2, StartSeconds = 6, DurationSeconds = 6, Visual = "a ship", Caption = "A ship came." },
        ],
    };
}
