using Avalonia.Headless.XUnit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Shouldly;
using SkiaSharp;
using TMConcept.Core.Chat;
using TMConcept.Core.Concepts;
using TMConcept.Core.Covers;
using TMConcept.Core.Engines;
using TMConcept.Core.Images;
using TMConcept.Core.Keys;
using TMConcept.Core.Media;
using TMConcept.Core.Models;
using TMConcept.Core.Paths;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Startup;
using TMConcept.Tests.Engines;
using TMConcept.Tests.Providers;
using static TMConcept.Tests.Desktop.VideoPageTests;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// Plan 0.1.93, the cover step in the real composition (fake servers, a fake engine and a fake image server only): with a cover text and a
/// cover image model chosen, the saved video gets <c>v1/cover.jpg</c> at the shape's size with its <c>cover.json</c>, the record says so and
/// counts what the cover paid; a cover that cannot be made leaves the video exactly as it is (no throw, its files kept, an error in the log,
/// marked coverless); without cover models nothing is asked and nothing changes.
/// </summary>
public sealed class CoverStepTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    private static ChatResponse Answer(string text) => new(text, new ChatUsage(500, 0, 0, 300), null, "stop", "r");

    private static string Prompts(int count) => "{\"prompts\":[" + string.Join(",", Enumerable.Range(1, count).Select(i => "{\"scene\":" + i + ",\"prompt\":\"picture " + i + "\"}")) + "]}";

    private static FramePixels Gradient() => new(16, 8, Enumerable.Range(0, 16 * 8).SelectMany(i => Enumerable.Repeat((byte)((i % 16 * 12) + (i / 16 * 6)), 3)).ToArray());

    private const string Cover = """{"hook":"Fire on water","image_prompt":"a Byzantine ship spraying fire at night","layout":"top","risk_zone":"bottom"}""";

    private static DesktopHarness Harness(FakeChat chat, FakeEngine engine, PictureImages images, Logs logs) => new(s =>
    {
        s.AddSingleton<IChatClientFactory>(chat);
        s.RemoveAll<IVideoEngine>();
        s.AddSingleton<IVideoEngine>(engine);
        s.AddSingleton<IMediaTools, FakeMedia>();
        s.RemoveAll<IImageEngine>();
        s.AddSingleton<IImageEngine>(images);
        s.AddSingleton<ILoggerProvider>(logs);
    });

    private static async Task<(Profile Profile, Concept Concept, ResolvedModel Code)> PrepareAsync(DesktopHarness h, bool cover)
    {
        await FirstRunTests.CreateAsync(h);
        var profile = new Profile { Name = "Byzantium", ContentLanguage = ContentLanguages.English, ConceptText = "Byzantine history." };
        await h.Get<IProfileStore>().SaveAsync(profile, None);
        await h.Get<IAppSession>().SelectProfileAsync(profile, None);
        await h.Get<IApiKeyStore>().SaveAsync(new ApiKey { Provider = "fal", Label = "k", Secret = "fake-test-key-video-4567" }, None);
        await h.Get<IApiKeyStore>().SaveAsync(new ApiKey { Provider = "anthropic", Label = "k", Secret = "fake-test-key-video-0123" }, None);
        var choices = h.Get<IStepModelStore>();
        await choices.SaveAsync(new StepModelChoice { Step = PipelineSteps.Images, ProfileId = profile.Id, Provider = "fal", Model = "fal-ai/flux-2/flash" }, None);
        if (cover)
        {
            await choices.SaveAsync(new StepModelChoice { Step = PipelineSteps.CoverText, ProfileId = profile.Id, Provider = "anthropic", Model = "claude-sonnet-5-5" }, None);
            await choices.SaveAsync(new StepModelChoice { Step = PipelineSteps.CoverImage, ProfileId = profile.Id, Provider = "fal", Model = "fal-ai/flux-2/flash" }, None);
        }

        var concept = new Concept
        {
            ProfileId = profile.Id, Title = "Greek fire", Topic = "Byzantine weapons", Summary = "s", Language = "en",
            Content = "[on screen: map]\nThe siege.\n[on screen: ships]\nThe fire.",
        };
        await h.Get<IConceptStore>().AddAsync([concept], None);
        var code = new ResolvedModel(h.Get<IModelCatalog>().Find("anthropic", "claude-sonnet-5-5")!,
            new ApiKey { Provider = "anthropic", Label = "k", Secret = "fake-test-key-video-0123" }, string.Empty);
        ((FakeMedia)h.Get<IMediaTools>()).Pixels = (_, _) => Gradient();
        return (profile, concept, code);
    }

    private static Task<VideoRecord> VideoAsync(DesktopHarness h, Profile profile, Concept concept, ResolvedModel code, List<VideoProgress>? reports = null) =>
        h.Get<IVideoPipeline>().RunAsync(new VideoJob(concept, profile, new VideoOptions { Engine = EngineKind.HyperFrames, Speech = false, Images = ImageSources.Model },
            code), reports is null ? null : new SyncProgress(reports.Add), None);

    [AvaloniaFact]
    public async Task TheSavedVideoGetsItsCoverAtTheShapesSizeAndPaysForIt()
    {
        var engine = new FakeEngine();
        var images = new PictureImages();
        var logs = new Logs();
        var chat = new FakeChat().Answer(_ => Answer(Prompts(2))).Answer(_ => Answer("```js\n" + engine.SampleCode + "\n```")).Answer(_ => Answer(Cover));
        using var h = Harness(chat, engine, images, logs);
        var (profile, concept, code) = await PrepareAsync(h, cover: true);
        var reports = new List<VideoProgress>();

        var record = await VideoAsync(h, profile, concept, code, reports);

        chat.Requests.Count.ShouldBe(3, "image prompts, code, the cover's words");
        chat.Requests[2].System.ShouldBe(CoverPrompt.Instructions);
        chat.Requests[2].User.ShouldContain("Title: Greek fire");
        chat.Requests[2].User.ShouldContain("Topic: Byzantine weapons");
        chat.Requests[2].User.ShouldContain("The siege.");
        var picture = images.Requests.Last();
        picture.Prompt.ShouldBe("a Byzantine ship spraying fire at night, no text");
        (picture.Width, picture.Height).ShouldBe((1080, 1920), "a tall video's cover");

        record.CoverState.ShouldBe(CoverState.Made);
        record.CoverPath.ShouldBe(record.Folder + "/" + VideoFolders.CoverFile);
        var library = h.Get<IAppPaths>().LibraryDirectory;
        using (var cover = SKBitmap.Decode(LibraryPaths.Resolve(library, record.CoverPath)).ShouldNotBeNull())
        {
            (cover.Width, cover.Height).ShouldBe((1080, 1920));
        }

        File.Exists(Path.Combine(LibraryPaths.Resolve(library, record.Folder), VideoFolders.CoverInfoFile)).ShouldBeTrue();
        File.Exists(Path.Combine(LibraryPaths.Resolve(library, record.Folder), CoverMaker.PictureFile)).ShouldBeFalse("the picture without words is deleted");

        var stored = (await h.Get<IVideoStore>().GetAsync(record.Id, None)).ShouldNotBeNull();
        (stored.CoverState, stored.CoverPath).ShouldBe((CoverState.Made, record.CoverPath));
        var costs = await h.Get<IVideoStore>().CostsAsync(record.Id, None);
        costs.Count(c => c.Step == PipelineSteps.CoverText).ShouldBe(1);
        costs.Single(c => c.Step == PipelineSteps.CoverImage).Usd.ShouldBe(0.03m);
        stored.TotalUsd.ShouldBe(record.TotalUsd, "the record in memory and the stored one count the cover the same");
        record.TotalUsd.ShouldBeGreaterThanOrEqualTo(costs.Where(c => c.Step == PipelineSteps.CoverText || c.Step == PipelineSteps.CoverImage).Sum(c => c.Usd),
            "the cover's money is in the video's total");
        reports[0].Plan.ShouldContain(VideoStepKind.Cover, "the cover has its row in the run's plan");
        logs.Errors.ShouldNotContain(e => e.Contains("cover", StringComparison.OrdinalIgnoreCase));
    }

    [AvaloniaFact]
    public async Task ACoverThatCannotBeMadeLeavesTheVideoAsItIs()
    {
        var engine = new FakeEngine();
        var images = new PictureImages();
        var logs = new Logs();
        const string wrong = """{"hook":"this hook has far too many words","image_prompt":"a ship","layout":"top","risk_zone":"bottom"}""";
        var chat = new FakeChat().Answer(_ => Answer(Prompts(2))).Answer(_ => Answer("```js\n" + engine.SampleCode + "\n```"))
            .Answer(_ => Answer(wrong)).Answer(_ => Answer(wrong));
        using var h = Harness(chat, engine, images, logs);
        var (profile, concept, code) = await PrepareAsync(h, cover: true);

        var record = await VideoAsync(h, profile, concept, code);

        chat.Requests.Count.ShouldBe(4, "the cover's words and their one repair");
        images.Requests.Count.ShouldBe(2, "the scenes only: no picture for an unusable cover text");
        record.CoverState.ShouldBe(CoverState.Failed);
        record.CoverPath.ShouldBeEmpty();
        var folder = LibraryPaths.Resolve(h.Get<IAppPaths>().LibraryDirectory, record.Folder);
        File.Exists(Path.Combine(folder, VideoFolders.VideoFile)).ShouldBeTrue("the video stays in the library");
        File.Exists(Path.Combine(folder, VideoFolders.CoverFile)).ShouldBeFalse();
        var stored = (await h.Get<IVideoStore>().GetAsync(record.Id, None)).ShouldNotBeNull();
        stored.CoverState.ShouldBe(CoverState.Failed);
        (await h.Get<IConceptStore>().GetAsync(concept.Id, None))!.Status.ShouldBe(ConceptStatus.Produced, "the video counts as made");
        (await h.Get<IVideoStore>().CostsAsync(record.Id, None)).Count(c => c.Step == PipelineSteps.CoverText).ShouldBe(2, "both paid calls are counted");
        logs.Errors.Where(e => e.Contains("cover", StringComparison.OrdinalIgnoreCase)).ShouldHaveSingleItem().ShouldContain("could not be made");
    }

    [AvaloniaFact]
    public async Task WithoutCoverModelsNothingIsAskedAndTheVideoIsAsBefore()
    {
        var engine = new FakeEngine();
        var images = new PictureImages();
        var chat = new FakeChat().Answer(_ => Answer(Prompts(2))).Answer(_ => Answer("```js\n" + engine.SampleCode + "\n```"));
        using var h = Harness(chat, engine, images, new Logs());
        var (profile, concept, code) = await PrepareAsync(h, cover: false);
        var reports = new List<VideoProgress>();

        var record = await VideoAsync(h, profile, concept, code, reports);

        chat.Requests.Count.ShouldBe(2);
        (record.CoverState, record.CoverPath).ShouldBe((CoverState.None, string.Empty));
        reports[0].Plan.ShouldNotContain(VideoStepKind.Cover);
    }

    /// <summary>An image server that paints a real picture for every request (scenes and cover) and keeps the requests.</summary>
    private sealed class PictureImages : IImageEngine
    {
        public List<ImageRequest> Requests { get; } = [];

        public string Code => "fal";

        public ImageEngineProblem? Problem(ResolvedModel model) => null;

        public Task<ImageResult> GenerateAsync(ImageRequest request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            Directory.CreateDirectory(Path.GetDirectoryName(request.Output)!);
            File.Copy(TextLayerTests.Picture(TestFolders.New("pictures-"), 96, 160), request.Output, overwrite: true);
            return Task.FromResult(new ImageResult(request.Output, 0.03m));
        }
    }

    /// <summary>Reports as they come (no thread hop).</summary>
    private sealed class SyncProgress(Action<VideoProgress> report) : IProgress<VideoProgress>
    {
        public void Report(VideoProgress value) => report(value);
    }

    /// <summary>Keeps the error lines of every logger.</summary>
    private sealed class Logs : ILoggerProvider
    {
        private readonly List<string> _errors = [];

        public IReadOnlyList<string> Errors
        {
            get
            {
                lock (_errors)
                {
                    return [.. _errors];
                }
            }
        }

        public ILogger CreateLogger(string categoryName) => new Logger(this);

        public void Dispose()
        {
        }

        private sealed class Logger(Logs owner) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Error;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                if (logLevel >= LogLevel.Error)
                {
                    lock (owner._errors)
                    {
                        owner._errors.Add(formatter(state, exception));
                    }
                }
            }
        }
    }
}
