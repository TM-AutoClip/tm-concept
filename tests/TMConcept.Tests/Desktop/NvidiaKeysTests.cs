using System.Net;
using Avalonia.Headless.XUnit;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using TMConcept.Core.Keys;
using TMConcept.Core.Models;
using TMConcept.Core.Settings;
using TMConcept.Desktop.Components;
using TMConcept.Desktop.Dialogs;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Startup;
using TMConcept.Desktop.ViewModels;
using TMConcept.Tests.Fakes;
using TMConcept.Tests.Providers;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// Plan 0.1.96 in the app's own container (fake server only): the NVIDIA trial terms are asked once and nothing starts or is sent before they
/// are accepted; the key page reads the key's models (on save and on "Refresh models") and the pickers' catalog offers them; the trial's 429
/// has its own text.
/// </summary>
public sealed class NvidiaKeysTests
{
    private const string Key = "nvapi-FAKEfake0123456789abcdefghijKLMNOP";

    private const string ModelList = """{"object":"list","data":[{"id":"z-ai/glm-5.3-flash"},{"id":"meta/llama-3.3-70b-instruct"},{"id":"nvidia/nv-embedqa-e5-v5"}]}""";

    [AvaloniaFact]
    public async Task NothingStartsBeforeTheTrialTermsAreAcceptedAndTheyAreAskedOnce()
    {
        var confirm = new FakeConfirm();
        confirm.Answers.Enqueue(false);
        var fake = new FakeHttp();
        using var h = new DesktopHarness(s =>
        {
            s.AddSingleton<IConfirmDialog>(confirm);
            s.AddSingleton(fake.Transport);
        });
        await FirstRunTests.CreateAsync(h);
        var gate = h.Get<IModelStartGate>();
        var text = h.Get<IAppText>();
        var catalog = h.Get<IModelCatalog>();
        var glm = catalog.Find("nvidia", "z-ai/glm-5.3-flash").ShouldNotBeNull();

        var declined = await gate.AllowAsync([glm], CancellationToken.None);

        declined.Ready.ShouldBeFalse();
        declined.Reason.ShouldBe(text.Format("picker.not_started.license", glm.Name));
        confirm.Asked.ShouldBe([text["nvidia.terms.title"]]);
        confirm.Messages.Single().ShouldContain("40");
        fake.Requests.ShouldBeEmpty("nothing was sent, no key was asked");
        h.Get<IAppSession>().Settings.AcceptedLicenses.ShouldNotContain(LicenseTermKeys.Nvidia);

        (await gate.AcceptLicensesAsync(glm)).ShouldBeTrue();
        (await gate.AcceptLicensesAsync(glm)).ShouldBeTrue();
        var anthropic = catalog.Find("anthropic", "claude-sonnet-5-5").ShouldNotBeNull();
        (await gate.AcceptLicensesAsync(anthropic)).ShouldBeTrue();
        confirm.Asked.Count.ShouldBe(2, "asked once more, then kept; another provider's model asks nothing");
        h.Get<IAppSession>().Settings.AcceptedLicenses.ShouldContain(LicenseTermKeys.Nvidia);
    }

    [AvaloniaFact]
    public async Task TheKeyPageReadsTheKeysModelsAndThePickersOfferThem()
    {
        var fake = new FakeHttp()
            .Answer(HttpStatusCode.OK, ModelList)
            .Answer(HttpStatusCode.OK, ModelList)
            .Answer(HttpStatusCode.OK, ModelList);
        using var h = new DesktopHarness(s =>
        {
            s.AddSingleton(fake.Transport);
            s.AddSingleton<AccountListFollowUp>();
            s.AddSingleton<RecordingKeySavedFollowUp>();
            s.AddSingleton<IKeySavedFollowUp>(p => p.GetRequiredService<RecordingKeySavedFollowUp>());
        });
        await FirstRunTests.CreateAsync(h);
        var followUp = h.Get<RecordingKeySavedFollowUp>();
        var keys = h.Get<KeysSettingsViewModel>();
        var text = h.Get<IAppText>();
        await keys.ActivateAsync();
        keys.Provider = keys.Providers.First(p => p.Code == "nvidia");
        keys.ListsModels.ShouldBeTrue();
        keys.Guide.ShouldBe(text["keys.guide.nvidia"]);
        keys.Policy.ShouldBe(text["keys.policy.nvidia"]);
        keys.Secret = Key;

        await keys.AddAsync();
        await followUp.SettledAsync();

        followUp.Saves.ShouldBe(["nvidia"]);
        fake.Requests.Count.ShouldBe(2, "the key test, then the model list read in the background after the save");
        h.Get<IAccountModelList>().Lists["nvidia"].Count.ShouldBe(3, "the save alone read the key's list");

        await keys.RefreshModelsAsync();

        keys.Keys.Single().Failed.ShouldBeFalse();
        keys.ModelsStatus.ShouldBe("✓ " + text.Format("keys.models.read", 3));
        fake.Requests.Count.ShouldBe(3, "\"Refresh models\" read the list once more");
        fake.Requests.ShouldAllBe(r => r.Uri == new Uri("https://integrate.api.nvidia.com/v1/models"));
        var offered = h.Get<IModelCatalog>().With(ModelCapability.Chat).Where(m => m.Provider == "nvidia").Select(m => m.Id).ToList();
        offered.ShouldContain("meta/llama-3.3-70b-instruct");
        offered.ShouldNotContain("nvidia/nv-embedqa-e5-v5");
        (await h.Get<IAccountModelCache>().GetAsync("nvidia", CancellationToken.None)).ShouldNotBeNull().Count.ShouldBe(3,
            "kept in the encrypted database for the next start");
        keys.Provider = keys.Providers.First(p => p.Code == "anthropic");
        keys.ListsModels.ShouldBeFalse("only a provider that lists its models has the button");
    }

    [AvaloniaFact]
    public async Task AFailedRefreshSaysWhetherAListIsKeptOrOnlyTheBuiltInModelsAreOffered()
    {
        const string Down = """{"title":"down","status":500}""";
        var fake = new FakeHttp()
            .Answer(HttpStatusCode.OK, ModelList)
            .Answer(HttpStatusCode.InternalServerError, Down)
            .Answer(HttpStatusCode.InternalServerError, Down)
            .Answer(HttpStatusCode.OK, ModelList)
            .Answer(HttpStatusCode.InternalServerError, Down);
        using var h = new DesktopHarness(s =>
        {
            s.AddSingleton(fake.Transport);
            s.AddSingleton<AccountListFollowUp>();
            s.AddSingleton<RecordingKeySavedFollowUp>();
            s.AddSingleton<IKeySavedFollowUp>(p => p.GetRequiredService<RecordingKeySavedFollowUp>());
        });
        await FirstRunTests.CreateAsync(h);
        var keys = h.Get<KeysSettingsViewModel>();
        var text = h.Get<IAppText>();
        var noneTail = text["keys.models.failed_none"].Split("{0}")[^1];
        var keptTail = text["keys.models.failed"].Split("{0}")[^1];
        await keys.ActivateAsync();
        keys.Provider = keys.Providers.First(p => p.Code == "nvidia");
        keys.Secret = Key;
        await keys.AddAsync();
        await h.Get<RecordingKeySavedFollowUp>().SettledAsync();

        await keys.RefreshModelsAsync();
        keys.ModelsStatus.ShouldStartWith("✗ ");
        keys.ModelsStatus.ShouldEndWith(noneTail, Case.Sensitive, "no list was ever read: only the built-in models");

        await keys.RefreshModelsAsync();
        keys.ModelsStatus.ShouldBe("✓ " + text.Format("keys.models.read", 3));

        await keys.RefreshModelsAsync();
        keys.ModelsStatus.ShouldEndWith(keptTail, Case.Sensitive, "the list read before stays");
        h.Get<IAccountModelList>().Lists["nvidia"].Count.ShouldBe(3);
        fake.Requests.Count.ShouldBe(5);
    }

    [Fact]
    public void TheTrialLimitHasItsOwnTextAndAnUnknownCodeTheGenericOne()
    {
        using var h = new DesktopHarness();
        var text = h.Get<IAppText>();

        ProviderErrors.Text(text, "rate.nvidia").ShouldBe(text["provider.fail.rate.nvidia"]);
        ProviderErrors.Text(text, "rate.nvidia").ShouldNotBe(text["provider.fail.rate"]);
        ProviderErrors.Text(text, "rate").ShouldBe(text["provider.fail.rate"]);
        ProviderErrors.Text(text, "something-new").ShouldBe(text["provider.fail.http"]);
        text.Use("tr");
        ProviderErrors.Text(text, "rate.nvidia").ShouldContain("NVIDIA deneme sınırı (dakikada 40)");
    }
}
