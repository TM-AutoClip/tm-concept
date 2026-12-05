using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using SkiaSharp;
using TMConcept.Core.Covers;
using TMConcept.Core.Frames;
using TMConcept.Core.Hardware;
using TMConcept.Core.Images;
using TMConcept.Core.Keys;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Core.Styles;
using TMConcept.Core.Videos;
using TMConcept.Engines.Images;
using TMConcept.Tests.Engines;

namespace TMConcept.Tests.Core;

/// <summary>
/// Plan 0.1.93, the cover: its size is the shape's (1080×1920 tall, 1920×1080 wide); the text model's answer is checked (a hook of at most
/// four words that does not only repeat the title, a picture prompt ending with "no text", two different bands) and repaired once; the
/// maker works in the order the graphics card needs (text model, card freed, image model's lease, picture, the program's words), replaces the
/// old cover only once the new one exists and deletes its intermediate files.
/// </summary>
public sealed class CoverTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    private static readonly CoverBrief Brief = new(Guid.NewGuid(), "Işığın Sırrı", "Bizans ateşi", "Bir gece limanda tuhaf bir ateş yandı.", "tr", "a tall frame");

    private static ResolvedModel Model(string provider, string id) =>
        new(new CatalogModel { Provider = provider, Id = id, Name = id }, new ApiKey { Provider = provider, Label = "k", Secret = "fake-test-key-cover" }, string.Empty);

    private static string Answer(string hook, string prompt = "a burning ship at night", string layout = "top", string risk = "bottom") =>
        JsonSerializer.Serialize(new Dictionary<string, string>
        {
            [CoverWriterBase.HookKey] = hook,
            [CoverWriterBase.PromptKey] = prompt,
            [CoverWriterBase.LayoutKey] = layout,
            [CoverWriterBase.RiskKey] = risk,
        });

    [Fact]
    public void ACoverIsAsLargeAsItsShapesFrame()
    {
        var frames = new FrameShapeCatalog([new PortraitFrame(), new LandscapeFrame()]);

        frames.Of(VideoFormat.Vertical).CoverSize.ShouldBe((1080, 1920), "a Short's cover");
        frames.Of(VideoFormat.Horizontal).CoverSize.ShouldBe((1920, 1080));
        frames.Of(540, 960).CoverSize.ShouldBe((1080, 1920), "a video rendered smaller still gets a full-size cover");
    }

    [Fact]
    public void TheAnswerIsCheckedAndThePictureNeverAsksForLetters()
    {
        var (text, problems) = CoverWriterBase.Read(Answer("Denizde yanan ateş"), Brief);
        problems.ShouldBeEmpty();
        text.ShouldBe(new CoverText("Denizde yanan ateş", "a burning ship at night, no text", TextZone.Top, TextZone.Bottom));
        CoverWriterBase.Read(Answer("Ateş", "a ship, no text."), Brief).Text!.ImagePrompt.ShouldBe("a ship, no text", "not added twice");

        CoverWriterBase.Read(Answer("bu kanca beş kelimeden oluşuyor"), Brief).Problems.ShouldHaveSingleItem().ShouldContain("5 words");
        CoverWriterBase.Read(Answer("IŞIĞIN SIRRI"), Brief).Problems.ShouldHaveSingleItem().ShouldContain("repeats", Case.Sensitive,
            "the title again, compared as Turkish (I/ı, İ/i)");
        CoverWriterBase.Read(Answer("Ateş", layout: "bottom"), Brief).Problems.ShouldHaveSingleItem().ShouldContain("same band");
        CoverWriterBase.Read(Answer("Ateş", layout: "left"), Brief).Problems.ShouldHaveSingleItem().ShouldContain("layout must be");
        CoverWriterBase.Read(Answer("Ateş", risk: "2"), Brief).Problems.ShouldHaveSingleItem().ShouldContain("risk_zone must be", Case.Sensitive, "a number is not a band");
        CoverWriterBase.Read(Answer(string.Empty, prompt: string.Empty), Brief).Problems.Count.ShouldBe(2);
        CoverWriterBase.Read("not json", Brief).Problems.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task AWrongAnswerIsRepairedOnceWithItsProblemsAndThenGivesUp()
    {
        var steps = new VideoStepProgress([(VideoStepKind.Cover, 4)], null);
        var writer = new ScriptedWriter([], Answer("bu kanca beş kelimeden oluşuyor"), Answer("Limanda ateş"));
        var text = await writer.WriteAsync(Brief, Model("anthropic", "m"), steps, None);

        text.Hook.ShouldBe("Limanda ateş");
        writer.Users.Count.ShouldBe(2);
        writer.Users[0].ShouldNotContain("problems");
        writer.Users[1].ShouldContain("the hook has 5 words");

        var stubborn = new ScriptedWriter([], Answer("IŞIĞIN SIRRI"), Answer("Işığın sırrı"));
        await Should.ThrowAsync<CoverException>(() => stubborn.WriteAsync(Brief, Model("anthropic", "m"), steps, None));
        stubborn.Users.Count.ShouldBe(2, "one repair, never a third call");
    }

    [Fact]
    public async Task TheTextModelLeavesTheCardBeforeTheImageModelTakesItAndTheProgramWritesTheWords()
    {
        var order = new List<string>();
        var folder = TestFolders.New("cover-");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, VideoFolders.CoverFile), "the old cover");
        var steps = new VideoStepProgress([(VideoStepKind.Cover, 4)], null);
        var engine = new DrawingEngine(order);
        var maker = Maker(order, engine);

        var file = await maker.MakeAsync(new CoverJob(Brief, Model("anthropic", "writer"), Model("fal", "painter"), folder, new PortraitFrame(), steps), None);

        order.ShouldBe(["text", "lease:fal/painter", "draw"], "an online text model never was on the card: nothing to free before the lease");
        engine.Requests.ShouldHaveSingleItem().ShouldSatisfyAllConditions(
            r => r.Prompt.ShouldEndWith(CoverWriterBase.NoText),
            r => (r.Width, r.Height).ShouldBe((1080, 1920)));
        file.ShouldBe(Path.Combine(folder, VideoFolders.CoverFile));
        using (var cover = SKBitmap.Decode(file).ShouldNotBeNull("the old cover was replaced by a picture"))
        {
            (cover.Width, cover.Height).ShouldBe((1080, 1920));
        }

        using var info = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, VideoFolders.CoverInfoFile)));
        info.RootElement.GetProperty("hook").GetString().ShouldBe("Limanda ateş");
        info.RootElement.GetProperty("layout").GetString().ShouldBe("top");
        info.RootElement.GetProperty("imageModel").GetString().ShouldBe("fal/painter");
        Directory.GetFiles(folder).Select(f => Path.GetFileName(f)!).Order(StringComparer.Ordinal).ToList()
            .ShouldBe([VideoFolders.CoverFile, VideoFolders.CoverInfoFile], "the picture without words and the half-written cover are gone");
        steps.Spent.ShouldHaveSingleItem().ShouldSatisfyAllConditions(c => c.Step.ShouldBe(PipelineSteps.CoverImage), c => c.Usd.ShouldBe(0.02m));
    }

    [Fact]
    public async Task ATextModelThatRunsHereLeavesTheCardBeforeTheImageModelTakesIt()
    {
        var order = new List<string>();
        var folder = TestFolders.New("cover-");
        var maker = Maker(order, new DrawingEngine(order));

        await maker.MakeAsync(new CoverJob(Brief, Model(ModelProviders.AppOllama, "gemma3:4b"), Model("fal", "painter"), folder, new PortraitFrame(),
            new VideoStepProgress([(VideoStepKind.Cover, 4)], null)), None);

        order.ShouldBe(["text", "free", "lease:fal/painter", "draw"], "text model → card freed → lease → picture");
    }

    [Fact]
    public async Task ACoverThatCannotBeDrawnHereCallsNoTextModel()
    {
        var order = new List<string>();
        var folder = TestFolders.New("cover-");
        var steps = new VideoStepProgress([(VideoStepKind.Cover, 4)], null);
        var broken = Maker(order, new DrawingEngine(order) { Missing = new ImageEngineProblem("image.tool_missing", "sd-cli is missing") });
        var nobody = Maker(order, new DrawingEngine(order));

        (await Should.ThrowAsync<CoverException>(() => broken.MakeAsync(
            new CoverJob(Brief, Model("anthropic", "writer"), Model("fal", "painter"), folder, new PortraitFrame(), steps), None)))
            .Message.ShouldContain("image.tool_missing");
        (await Should.ThrowAsync<CoverException>(() => nobody.MakeAsync(
            new CoverJob(Brief, Model("anthropic", "writer"), Model("replicate", "painter"), folder, new PortraitFrame(), steps), None)))
            .Message.ShouldContain("no image engine");

        order.ShouldBeEmpty("the image model is checked before the text model is called and paid");
        steps.Spent.ShouldBeEmpty();
    }

    [Fact]
    public async Task AFailedPictureKeepsTheOldCoverAndLeavesNoIntermediateFile()
    {
        var order = new List<string>();
        var folder = TestFolders.New("cover-");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, VideoFolders.CoverFile), "the old cover");
        var maker = Maker(order, new DrawingEngine(order) { Fail = true });

        await Should.ThrowAsync<InvalidOperationException>(() => maker.MakeAsync(
            new CoverJob(Brief, Model("anthropic", "writer"), Model("fal", "painter"), folder, new LandscapeFrame(), new VideoStepProgress([], null)), None));

        File.ReadAllText(Path.Combine(folder, VideoFolders.CoverFile)).ShouldBe("the old cover", "the old cover goes only when a new one exists");
        Directory.GetFiles(folder).Select(f => Path.GetFileName(f)!).ToList().ShouldBe([VideoFolders.CoverFile]);
    }

    [Fact]
    public void TheEstimateCountsTheCoverOnlyWhenBothModelsAreChosenAndALocalPictureIsFree()
    {
        var calculator = new TMConcept.Core.Costs.CostCalculator();
        var prompt = new CoverPrompt();
        var line = new CoverCostLine(calculator, prompt);
        var text = new CatalogModel { Provider = "anthropic", Id = "writer", InputUsd = 3, OutputUsd = 15 };
        var online = new CatalogModel { Provider = "fal", Id = "painter", ImageUsd = 0.04m };
        var local = new CatalogModel { Provider = "local", Id = "z-image-turbo", ImageUsd = 0.04m };
        var concept = new TMConcept.Core.Concepts.Concept { Title = "Greek fire", Topic = "weapons" };
        var spoken = new List<TMConcept.Core.Scenes.Scene> { new(1, "map", "The siege.") };
        VideoCostInput Input(CatalogModel? cover, CatalogModel? picture) =>
            new(concept, new Profile { Name = "p" }, null, null, null, null, true, null, spoken, spoken, new TMConcept.Core.Render.RenderInput())
            {
                CoverText = cover,
                CoverImage = picture,
            };

        line.Estimate(Input(null, null)).ShouldBe(TMConcept.Core.Costs.CostEstimate.Zero);
        line.Estimate(Input(text, null)).ShouldBe(TMConcept.Core.Costs.CostEstimate.Zero, "no picture model, no cover");
        var paid = line.Estimate(Input(text, online));
        paid.InputTokens.ShouldBeGreaterThan(0, "the prompt with the narration");
        var free = line.Estimate(Input(text, local));
        (paid.MaxUsd - free.MaxUsd).ShouldBe(0.04m, "one online picture; a local one costs nothing");
        free.MaxUsd.ShouldBeGreaterThan(0, "the online text call");

        // The high end is two text calls (the first and its one repair, each with the whole prompt); the low end the first call alone.
        var profile = new Profile { Name = "p" };
        var tokens = calculator.Tokens(prompt.System + prompt.User(new CoverBrief(Guid.Empty, concept.Title, concept.Topic, "The siege.",
            profile.ContentLanguage, string.Empty), []), profile.ContentLanguage);
        var one = calculator.EstimateChat(text, tokens, 0, prompt.OutputTokens / 4, prompt.OutputTokens);
        var full = calculator.EstimateChat(text, tokens, 0, prompt.OutputTokens, prompt.OutputTokens);
        free.MinUsd.ShouldBe(one.MinUsd);
        free.MaxUsd.ShouldBe(one.MaxUsd + full.MaxUsd);
        free.MaxUsd.ShouldBeGreaterThan(2 * one.MinUsd, "the repair is in the worst case");
    }

    private static CoverMaker Maker(List<string> order, DrawingEngine engine)
    {
        var gpu = new RecordingCoordinator(order);
        return new CoverMaker(new ScriptedWriter(order, Answer("Limanda ateş")), new GeneratedCoverImageSource([engine], gpu),
            new SkiaTextLayerRenderer(new VideoFontFiles(), Styled.Resolver), gpu, NullLogger<CoverMaker>.Instance);
    }

    /// <summary>A writer whose model answers from a list (the base checks and repairs as in the app).</summary>
    private sealed class ScriptedWriter(List<string> order, params string[] answers) : CoverWriterBase(new CoverPrompt())
    {
        private readonly Queue<string> _answers = new(answers);

        public List<string> Users { get; } = [];

        protected override Task<string> AskAsync(CoverBrief brief, ResolvedModel model, string user, IVideoStepProgress steps, CancellationToken cancellationToken)
        {
            order.Add("text");
            Users.Add(user);
            return Task.FromResult(_answers.Dequeue());
        }
    }

    /// <summary>An image engine that paints a real picture (or fails) and notes when it draws.</summary>
    private sealed class DrawingEngine(List<string> order) : IImageEngine
    {
        public bool Fail { get; init; }

        public ImageEngineProblem? Missing { get; init; }

        public List<ImageRequest> Requests { get; } = [];

        public string Code => "fal";

        public ImageEngineProblem? Problem(ResolvedModel model) => Missing;

        public Task<ImageResult> GenerateAsync(ImageRequest request, CancellationToken cancellationToken)
        {
            order.Add("draw");
            Requests.Add(request);
            if (Fail)
            {
                throw new InvalidOperationException("the image server failed");
            }

            File.Copy(TextLayerTests.Picture(Path.GetDirectoryName(request.Output)! + "-pictures", 64, 96), request.Output, overwrite: true);
            return Task.FromResult(new ImageResult(request.Output, 0.02m));
        }
    }

    /// <summary>Grants every lease at once and notes the card's changes in the shared order.</summary>
    private sealed class RecordingCoordinator(List<string> order) : IGpuCoordinator
    {
        public ILocalModel? Loaded => null;

        public event EventHandler? Changed
        {
            add { }
            remove { }
        }

        public Task<IGpuLease> AcquireAsync(IModel model, ModelMemoryNeed? need, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IGpuLease?> TryAcquireAsync(IModel model, TimeSpan wait, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IGpuLease> AcquireAsync(CatalogModel model, CancellationToken cancellationToken)
        {
            order.Add("lease:" + model.Provider + "/" + model.Id);
            return Task.FromResult<IGpuLease>(new Lease());
        }

        public Task FreeAsync(CancellationToken cancellationToken)
        {
            order.Add("free");
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<string>> RetryStuckAsync(IModel keep, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<string>>([]);

        private sealed class Lease : IGpuLease
        {
            public IModel Model => throw new NotSupportedException();

            public bool OnCard => true;

            public VramReading Memory => VramReading.None;

            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }
}
