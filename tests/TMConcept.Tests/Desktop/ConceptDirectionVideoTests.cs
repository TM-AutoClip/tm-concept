using Avalonia.Headless.XUnit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;
using TMConcept.Core.Chat;
using TMConcept.Core.Concepts;
using TMConcept.Core.Engines;
using TMConcept.Core.Keys;
using TMConcept.Core.Media;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;
using TMConcept.Core.Speech;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Dialogs;
using TMConcept.Desktop.Startup;
using TMConcept.Tests.Providers;
using static TMConcept.Tests.Desktop.VideoPageTests;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// Plan 0.1.90 (the direction is the job's), end to end with fakes (no real model, voice or ffmpeg): a concept stored with its own direction
/// is made in that direction whatever its profile's last chosen one is; a vertical concept of a horizontal profile is rendered tall and a
/// horizontal one wide, through the app's own pipeline and job shape.
/// </summary>
public sealed class ConceptDirectionVideoTests
{
    private const string Content = "[on screen: a map]\nIn 672 the city was under siege.\n[on screen: burning ships]\nA strange fire burned on the water.";

    private static ChatResponse Code(string code) => new("```js\n" + code + "\n```", new ChatUsage(500, 0, 0, 800), null, "end_turn", "r");

    [AvaloniaFact]
    public async Task EachConceptIsRenderedInItsOwnDirection()
    {
        var engine = new FakeEngine();
        var chat = new FakeChat().Answer(_ => Code(engine.SampleCode)).Answer(_ => Code(engine.SampleCode));
        using var h = new DesktopHarness(s =>
        {
            s.AddSingleton<IChatClientFactory>(chat);
            s.RemoveAll<IVideoEngine>();
            s.AddSingleton<IVideoEngine>(engine);
            s.AddSingleton<IMediaTools, FakeMedia>();
            s.RemoveAll<ISpeechEngine>();
            s.AddSingleton<ISpeechEngine>(new FakeVoice());
            s.AddSingleton<IConfirmDialog>(new FakeConfirm());
        });
        await FirstRunTests.CreateAsync(h);
        var profile = new Profile
        {
            Name = "Byzantium", ContentLanguage = ContentLanguages.English, ConceptText = "x", Format = VideoFormat.Horizontal,
            TargetSecondsVertical = 60, TargetSecondsHorizontal = 600,
        };
        await h.Get<IProfileStore>().SaveAsync(profile, CancellationToken.None);
        await h.Get<IAppSession>().SelectProfileAsync(profile, CancellationToken.None);
        var key = new ApiKey { Provider = "anthropic", Label = "k", Secret = "fake-test-key-video-0123" };
        await h.Get<IApiKeyStore>().SaveAsync(key, CancellationToken.None);
        var tall = new Concept
        {
            ProfileId = profile.Id, Title = "Greek fire", Summary = "s", Content = Content, Language = "en", Status = ConceptStatus.Queued,
            Format = VideoFormat.Vertical, TargetSeconds = 60,
        };
        var wide = new Concept
        {
            ProfileId = profile.Id, Title = "The walls", Summary = "s", Content = Content, Language = "en", Status = ConceptStatus.Queued,
            Format = VideoFormat.Horizontal, TargetSeconds = 600,
        };
        await h.Get<IConceptStore>().AddAsync([tall, wide], CancellationToken.None);
        var model = new ResolvedModel(h.Get<IModelCatalog>().Find("anthropic", "claude-sonnet-5-5")!, key, string.Empty);

        foreach (var (concept, size) in new[] { (tall, (1080, 1920)), (wide, (1920, 1080)) })
        {
            var stored = (await h.Get<IConceptStore>().GetAsync(concept.Id, CancellationToken.None)).ShouldNotBeNull();
            stored.Format.ShouldBe(concept.Format, "the concept keeps its direction in the database");
            await h.Get<IVideoPipeline>().RunAsync(new VideoJob(stored, profile, new VideoOptions { Speech = false }, model), null, CancellationToken.None);
            var input = engine.Input.ShouldNotBeNull();
            (input.Width, input.Height).ShouldBe(size, concept.Title + " is rendered in its own direction, not the profile's (horizontal)");
        }
    }
}
