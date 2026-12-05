using Avalonia.Headless.XUnit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using TMConcept.Core.Chat;
using TMConcept.Core.Hardware;
using TMConcept.Core.Keys;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Core.Providers;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Music;
using TMConcept.Desktop.ViewModels;
using TMConcept.Providers.Catalog;
using TMConcept.Tests.Fakes;
using TMConcept.Tests.Providers;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// Plan 0.1.95 (the providers' common base): a model the provider says a saved key cannot reach ("not found for account") is greyed for that
/// key and no step starts with it, until the key changes or is deleted; a model whose provider retired it is offered nowhere, and a step whose
/// saved model it is says "removed, choose a new model" without putting another model in its place.
/// </summary>
public sealed class ProviderBaseTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    [AvaloniaFact]
    public async Task ANotFoundForAccountAnswerGreysTheModelForThatKeyUntilTheKeyChanges()
    {
        using var h = new DesktopHarness();
        var profile = await ProfileAsync(h);
        var keys = h.Get<IApiKeyStore>();
        var key = new ApiKey { Provider = "anthropic", Label = "mine", Secret = "fake-test-key-aaaaaaaaaaaaaaaa" };
        await keys.SaveAsync(key, None);
        var catalog = h.Get<IModelCatalog>();
        var haiku = catalog.Find("anthropic", "claude-haiku-5-5")!;
        var sonnet = catalog.Find("anthropic", "claude-sonnet-5-5")!;
        var access = h.Get<IModelAccessStore>();
        var fake = new FakeChat().AnswerAsync(_ => Task.FromException<ChatResponse>(NoAccess())).AnswerAsync(_ => Task.FromException<ChatResponse>(NoAccess()))
            .AnswerAsync(_ => Task.FromException<ChatResponse>(NoAccess()));
        var chats = new AccessMarkingChatClientFactory(fake, access, NullLogger<AccessMarkingChatClientFactory>.Instance);

        (await Should.ThrowAsync<ProviderException>(() => chats.Create(haiku, key.Secret).SendAsync(new ChatRequest("s", "u"), None))).IsNoAccess.ShouldBeTrue();

        access.IsGreyed(haiku).ShouldBeTrue();
        (await access.BlocksAsync(key.Id, haiku, None)).ShouldBeTrue();
        access.IsGreyed(sonnet).ShouldBeFalse();
        var choice = new StepModelChoice { Step = PipelineSteps.Concepts, ProfileId = profile.Id, Provider = "anthropic", Model = haiku.Id };
        (await h.Get<IStepModelResolver>().TryResolveAsync(PipelineSteps.Concepts, choice, None)).Missing.ShouldBe(MissingReason.NoAccess);
        var picker = h.Get<StepPickerViewModel>();
        await picker.LoadAsync(profile.Scope(), ContentLanguages.English, PipelineSteps.ConceptPage);
        var entry = picker.Row(PipelineSteps.Concepts)!.Options.Single(o => o.Model?.Id == haiku.Id);
        entry.IsUnreachable.ShouldBeTrue();
        entry.IsOk.ShouldBeFalse();
        entry.Label.ShouldEndWith(h.Get<IAppText>()["models.unreachable"]);
        picker.Row(PipelineSteps.Concepts)!.Options.Single(o => o.Model?.Id == sonnet.Id).IsUnreachable.ShouldBeFalse();

        // A call that was not made with a saved key (a sign-in) marks nothing.
        await Should.ThrowAsync<ProviderException>(() => chats.Create(sonnet, "not-a-saved-key").SendAsync(new ChatRequest("s", "u"), None));
        access.IsGreyed(sonnet).ShouldBeFalse();

        // The key gets another value: what the provider said of the old one is deleted, the step can start again.
        key.Secret = "fake-test-key-bbbbbbbbbbbbbbbb";
        await keys.SaveAsync(key, None);
        access.IsGreyed(haiku).ShouldBeFalse();
        (await access.BlocksAsync(key.Id, haiku, None)).ShouldBeFalse();
        (await h.Get<IStepModelResolver>().TryResolveAsync(PipelineSteps.Concepts, choice, None)).Missing.ShouldBe(MissingReason.None);

        // Marked again, then the key is deleted: its marks go with it.
        await Should.ThrowAsync<ProviderException>(() => chats.Create(haiku, key.Secret).SendAsync(new ChatRequest("s", "u"), None));
        access.IsGreyed(haiku).ShouldBeTrue();
        await keys.DeleteAsync(key.Id, None);
        access.IsGreyed(haiku).ShouldBeFalse();
        (await access.BlocksAsync(key.Id, haiku, None)).ShouldBeFalse();
    }

    [AvaloniaFact]
    public async Task AModelWhoseRetirementDateHasComeIsHiddenAndItsSavedChoiceSaysRemoved()
    {
        using var h = new DesktopHarness();
        var profile = await ProfileAsync(h);
        var sonnet = h.Get<IModelCatalog>().Find("anthropic", "claude-sonnet-5-5")!;
        h.Get<IEmbeddedModelCatalog>().AddModels([Like(sonnet, "claude-old-test", "2020-01-01"), Like(sonnet, "claude-later-test", "2999-01-01")]);
        var store = h.Get<IStepModelStore>();
        var saved = new StepModelChoice { Step = PipelineSteps.Concepts, ProfileId = profile.Id, Provider = "anthropic", Model = "claude-old-test" };
        await store.SaveAsync(saved, None);

        var picker = h.Get<StepPickerViewModel>();
        await picker.LoadAsync(profile.Scope(), ContentLanguages.English, PipelineSteps.ConceptPage);
        var row = picker.Row(PipelineSteps.Concepts)!;
        var text = h.Get<IAppText>();

        row.Options.ShouldNotContain(o => o.Model != null && o.Model.Id == "claude-old-test");
        row.Options.ShouldContain(o => o.Model != null && o.Model.Id == "claude-later-test", "a date still to come keeps the model");
        row.Selected!.Kind.ShouldBe(StepOptionKind.Unavailable);
        (await picker.PrepareAsync([PipelineSteps.Concepts], "install.purpose.concepts", None)).ShouldBeFalse();
        row.Note.ShouldBe(text["models.unavailable.retired"]);
        (await store.GetAsync(PipelineSteps.Concepts, profile.Scope(), None))!.Model.ShouldBe("claude-old-test", "never switched silently");
        (await h.Get<IStepModelResolver>().TryResolveAsync(PipelineSteps.Concepts, saved, None)).Missing.ShouldBe(MissingReason.Retired);
    }

    /// <summary>Review of plan 0.1.95: a mark that cannot be written never takes the place of the provider's "not found for account".</summary>
    [Fact]
    public async Task AMarkThatCannotBeWrittenLeavesTheProvidersErrorToTheCaller()
    {
        var fake = new FakeChat().AnswerAsync(_ => Task.FromException<ChatResponse>(NoAccess()));
        var chats = new AccessMarkingChatClientFactory(fake, new BrokenAccessStore(), NullLogger<AccessMarkingChatClientFactory>.Instance);
        var model = new CatalogModel { Provider = "anthropic", Id = "x", Name = "x", Capabilities = ModelCapability.Chat };

        var error = await Should.ThrowAsync<ProviderException>(() => chats.Create(model, "fake-test-key-aaaaaaaaaaaaaaaa").SendAsync(new ChatRequest("s", "u"), None));

        error.IsNoAccess.ShouldBeTrue();
        error.Code.ShouldBe("no_access");
    }

    /// <summary>
    /// Review of plan 0.1.95: a retired music model (here one the repository catalog lists) is not in the music list, and a page whose last
    /// choice it was leaves the choice empty and says "removed, choose a new model" with the step pickers' words, until the user chooses.
    /// </summary>
    [AvaloniaFact]
    public async Task ARetiredMusicModelIsNotListedAndItsSavedChoiceSaysRemoved()
    {
        using var h = new DesktopHarness(s =>
        {
            s.RemoveAll<IGpuInfo>();
            s.AddSingleton<IGpuInfo>(new FakeGpu(new GpuReport([], false, true)));
        });
        const string Lyria = "google/lyria-3-clip-preview";
        var music = new MusicGenerateViewModel(h.Get<IMusicModelList>());
        await music.LoadAsync(null, Lyria);
        music.Models.ShouldContain(o => o.Key == Lyria, "listed while it is not retired");
        music.Removed.ShouldBeEmpty();

        h.Get<IRetiredModelList>().Replace([Lyria]);
        await music.LoadAsync(null, Lyria);

        music.Models.ShouldNotContain(o => o.Key == Lyria);
        h.Get<TMConcept.Core.Music.IMusicGenerators>().Models.ShouldNotContain(m => m.Id == "lyria-3-clip-preview");
        music.Model.ShouldBeNull("nothing is put in its place");
        music.Removed.ShouldBe(h.Get<IAppText>()["models.unavailable.retired"]);
        music.Model = music.Models[0];
        music.Removed.ShouldBeEmpty("the user chose another model");
    }

    /// <summary>
    /// Review of plan 0.1.95: when work starts (a queued video, "make the cover again") a retired model says "removed, choose a new model" and
    /// a key the provider says cannot reach the model says so; only the other reasons get the page's "choose a model".
    /// </summary>
    [AvaloniaFact]
    public void AStepModelNotReadyAtWorkSaysWhyRetiredAndNoAccessIncluded()
    {
        using var h = new DesktopHarness();
        var text = h.Get<IAppText>();
        var missing = h.Get<IMissingModelText>();

        missing.Of(MissingReason.Retired, "anthropic", "video.no_model").ShouldBe(text["models.unavailable.retired"]);
        missing.Of(MissingReason.NoAccess, "anthropic", "video.no_model").ShouldBe(text.Format("models.no_access", "anthropic"));
        missing.Of(MissingReason.Key, "anthropic", "produced.cover.no_models").ShouldBe(text.Format("concepts.no_key", "anthropic"));
        missing.Of(MissingReason.Model, "anthropic", "produced.cover.no_models").ShouldBe(text["produced.cover.no_models"]);
        missing.Of(MissingReason.Unknown, "anthropic", "video.no_model").ShouldBe(text["video.no_model"]);
        text.Format("models.no_access", "anthropic").ShouldNotBe(text["video.no_model"]);
    }

    private static ProviderException NoAccess() =>
        new("Anthropic: HTTP 404. Function 'x': Not found for account 'y'") { Code = "no_access", Status = 404 };

    private static CatalogModel Like(CatalogModel model, string id, string retiresOn) => new()
    {
        Provider = model.Provider, Id = id, Name = id, Capabilities = model.Capabilities, Efforts = [.. model.Efforts], InputUsd = model.InputUsd,
        OutputUsd = model.OutputUsd, ContextTokens = model.ContextTokens, MaxOutputTokens = model.MaxOutputTokens, RetiresOn = retiresOn,
    };

    private static async Task<Profile> ProfileAsync(DesktopHarness h)
    {
        await FirstRunTests.CreateAsync(h);
        var profile = new Profile { Name = "P", ContentLanguage = ContentLanguages.English, ConceptText = "x" };
        await h.Get<IProfileStore>().SaveAsync(profile, None);
        return profile;
    }
}
