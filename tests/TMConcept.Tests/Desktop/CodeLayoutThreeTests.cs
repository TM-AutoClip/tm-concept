using Avalonia.Headless.XUnit;
using Shouldly;
using TMConcept.Core.Keys;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// Code layout 3 (0.1.86): the step model resolver answers through <see cref="IStepModelResolver.TryResolveAsync"/> with the reason of a
/// missing model and never another model in its place; the key comes from one source per origin; the content language has one provider.
/// </summary>
public sealed class CodeLayoutThreeTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    [AvaloniaFact]
    public void EveryOriginOfACatalogModelHasExactlyOneKeySource()
    {
        using var h = new DesktopHarness();
        h.Get<IEnumerable<IOriginKeySource>>().Select(s => s.Origin).Order()
            .ShouldBe([ModelOrigin.Local, ModelOrigin.AppOllama, ModelOrigin.Endpoint, ModelOrigin.Online]);
    }

    [AvaloniaFact]
    public async Task TheResolverSaysWhatIsMissingAndNeverPicksAnotherModel()
    {
        using var h = new DesktopHarness();
        await FirstRunTests.CreateAsync(h);
        var resolver = h.Get<IStepModelResolver>();
        var catalog = h.Get<IModelCatalog>();

        var off = await resolver.TryResolveAsync(PipelineSteps.Topics, null, None);
        (off.Model, off.Missing, off.Ready).ShouldBe((null, MissingReason.Model, false));
        var offChoice = new StepModelChoice { Step = PipelineSteps.Topics, Provider = ModelProviders.Off, Model = "x" };
        (await resolver.TryResolveAsync(PipelineSteps.Topics, offChoice, None)).Missing.ShouldBe(MissingReason.Model);

        var unknown = await resolver.TryResolveAsync(PipelineSteps.Topics,
            new StepModelChoice { Step = PipelineSteps.Topics, Provider = "anthropic", Model = "no-such-model" }, None);
        unknown.Model.ShouldBeNull("an unknown model is said, never replaced by another one");
        unknown.Missing.ShouldBe(MissingReason.Unknown);

        var online = catalog.All.First(m => m.Origin == ModelOrigin.Online && m.Provider == "anthropic");
        var choice = new StepModelChoice { Step = PipelineSteps.Topics, Provider = online.Provider, Model = online.Id };
        var noKey = await resolver.TryResolveAsync(PipelineSteps.Topics, choice, None);
        (noKey.Model, noKey.Missing).ShouldBe((null, MissingReason.Key), "no key: no model, and no other provider's model either");
        var thrown = await Should.ThrowAsync<ModelNotReadyException>(() => resolver.ResolveAsync(PipelineSteps.Topics, choice, None));
        thrown.Missing.ShouldBe(MissingReason.Key);

        await h.Get<IApiKeyStore>().SaveAsync(new ApiKey { Provider = online.Provider, Label = "test", Secret = "sk-test" }, None);
        var ready = await resolver.TryResolveAsync(PipelineSteps.Topics, choice, None);
        ready.Ready.ShouldBeTrue();
        (ready.Model!.Model.Provider, ready.Model.Model.Id, ready.Model.Key.Label).ShouldBe((online.Provider, online.Id, "test"));

        var local = catalog.All.First(m => m.Origin == ModelOrigin.Local);
        var localOutcome = await resolver.TryResolveAsync(PipelineSteps.Speech,
            new StepModelChoice { Step = PipelineSteps.Speech, Provider = local.Provider, Model = local.Id }, None);
        (localOutcome.Model!.Model.Id, localOutcome.Model.Key.Provider).ShouldBe((local.Id, ModelProviders.Local), "a local model needs no key");
    }

    [Fact]
    public void TheContentLanguageHasOneAnswer()
    {
        var languages = new ContentLanguageProvider();
        languages.ForInterface("tr").ShouldBe(ContentLanguages.Turkish);
        languages.ForInterface("en").ShouldBe(ContentLanguages.English);
        languages.ForInterface("xx").ShouldBe(ContentLanguages.English, "an interface language videos cannot be made in starts English");
        languages.ForInterface(null).ShouldBe(ContentLanguages.English);
        languages.PromptLanguage(ContentLanguages.Turkish).ShouldBe(ContentLanguages.Turkish);
        languages.PromptLanguage(ContentLanguages.German).ShouldBe(ContentLanguages.English, "the prompts are Turkish or English");
        languages.PromptLanguage("zz").ShouldBe(ContentLanguages.English);
        languages.Of(new Profile { ContentLanguage = ContentLanguages.German }, "tr").ShouldBe(ContentLanguages.German, "the profile's language first");
        languages.Of(null, "tr").ShouldBe(ContentLanguages.Turkish);
        foreach (var code in ContentLanguages.All)
        {
            languages.PromptLanguage(code).ShouldBe(OutputLanguages.Of(code).PromptLanguage);
        }
    }

    [Fact]
    public void AProviderCodeIsReadOnce()
    {
        new ProviderCode(ModelProviders.Off).Origin.ShouldBe(ModelOrigin.Off);
        new ProviderCode(ModelProviders.Off).RunsHere.ShouldBeFalse();
        new CatalogModel { Provider = ModelProviders.AppOllama }.Origin.ShouldBe(new ProviderCode(ModelProviders.AppOllama).Origin);
    }
}
