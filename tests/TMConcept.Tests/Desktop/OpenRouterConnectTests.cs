using System.Net;
using Avalonia.Headless.XUnit;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using TMConcept.Core.Keys;
using TMConcept.Core.Models;
using TMConcept.Desktop.Dialogs;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Os;
using TMConcept.Desktop.ViewModels;
using TMConcept.Providers.OAuth;
using TMConcept.Tests.Fakes;
using TMConcept.Tests.Providers;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// Plan 0.1.97 in the app's own container (fake key exchange and models list only): "Connect with OpenRouter" on the key page writes the
/// key as the row "OpenRouter (connection)", the free models are read right after and the pickers offer them as free-tier models,
/// "Disconnect" asks, deletes the row for good and points to OpenRouter's key page.
/// </summary>
public sealed class OpenRouterConnectTests : IDisposable
{
    private const string NewKey = "sk-or-" + "v1-FAKEfake0123456789abcdefghijKLMNOPqrstuv";

    private const string FreeList = """
        {"data":[{"id":"meta-llama/llama-3.3-70b-instruct:free","architecture":{"output_modalities":["text"]}},{"id":"anthropic/claude-sonnet-5.5"}]}
        """;

    private readonly HttpClient _local = new() { Timeout = TimeSpan.FromSeconds(10) };

    public void Dispose() => _local.Dispose();

    [AvaloniaFact]
    public async Task ConnectingAddsTheConnectionRowReadsTheFreeModelsAndDisconnectDeletesIt()
    {
        var fake = new FakeHttp().Answer(HttpStatusCode.OK, $$"""{"key":"{{NewKey}}"}""").Answer(HttpStatusCode.OK, FreeList);
        var browser = new RedirectingBrowser(_local);
        var confirm = new FakeConfirm();
        using var h = new DesktopHarness(s =>
        {
            s.AddSingleton(fake.Transport);
            s.AddSingleton<IShellLauncher>(browser);
            s.AddSingleton<IConfirmDialog>(confirm);
            s.AddSingleton<AccountListFollowUp>();
            s.AddSingleton<RecordingKeySavedFollowUp>();
            s.AddSingleton<IKeySavedFollowUp>(p => p.GetRequiredService<RecordingKeySavedFollowUp>());
        });
        await FirstRunTests.CreateAsync(h);
        var text = h.Get<IAppText>();
        var keys = h.Get<KeysSettingsViewModel>();
        await keys.ActivateAsync();
        keys.KeySignIns.Select(p => p.Provider).ShouldBe(["openrouter"], "one panel per registered key sign-in");
        keys.Provider = keys.Providers.First(p => p.Code != "openrouter" && !p.IsEndpoint);
        keys.KeySignIn.ShouldBeNull("a provider without a key sign-in has no panel");
        keys.IsKeySignIn.ShouldBeFalse();
        keys.Provider = keys.Providers.First(p => p.Code == "openrouter");
        keys.IsKeySignIn.ShouldBeTrue();
        var panel = keys.KeySignIn.ShouldNotBeNull();
        panel.ConnectText.ShouldBe(text.Format("keysignin.connect", "OpenRouter"));
        keys.IsKey.ShouldBeTrue("the API key form stays as the other way in");
        panel.Connected.ShouldBeFalse();
        panel.Note.ShouldBe(text["keysignin.note.openrouter"]);

        await panel.ConnectCommand.ExecuteAsync(null);
        await h.Get<RecordingKeySavedFollowUp>().SettledAsync();

        panel.Failed.ShouldBeFalse(panel.Status);
        panel.Connected.ShouldBeTrue();
        panel.Status.ShouldBe("✓ " + text.Format("keysignin.connected", "OpenRouter"));
        browser.Opened.ShouldHaveSingleItem().Host.ShouldBe("openrouter.ai");
        await UntilAsync(() => keys.Keys.Count == 1); // the key list reads again on the connection's change
        var row = keys.Keys.ShouldHaveSingleItem();
        row.Key.Id.ShouldBe(OpenRouterKeySignIn.KeyId);
        row.Label.ShouldBe(text.Format("keysignin.row_label", "OpenRouter"));
        row.Masked.ShouldNotContain(NewKey);
        h.Get<RecordingKeySavedFollowUp>().Saves.ShouldBe(["openrouter"]);
        h.Get<IAccountModelList>().Lists["openrouter"].ShouldBe(["meta-llama/llama-3.3-70b-instruct:free"]);
        var free = h.Get<IModelCatalog>().Find("openrouter", "meta-llama/llama-3.3-70b-instruct:free").ShouldNotBeNull();
        free.FreeTier.ShouldBeTrue();
        h.Get<IModelCatalog>().With(ModelCapability.Chat).ShouldContain(m => m.Provider == "openrouter" && !m.FreeTier,
            "the paid built-in models stay offered");

        confirm.Answers.Enqueue(false);
        await panel.DisconnectCommand.ExecuteAsync(null);
        keys.Keys.Count.ShouldBe(1, "declined: nothing deleted");

        await panel.DisconnectCommand.ExecuteAsync(null);
        confirm.Dangers.ShouldAllBe(d => d);
        confirm.Messages.Last().ShouldBe(text.Format("keysignin.disconnect.message", "OpenRouter"));
        panel.Connected.ShouldBeFalse();
        await UntilAsync(() => keys.Keys.Count == 0);
        (await h.Get<IApiKeyStore>().ListAsync(null, CancellationToken.None)).ShouldBeEmpty("deleted for good");
        panel.OpenRevokePageCommand.Execute(null);
        browser.Opened.Last().ShouldBe(new Uri("https://openrouter.ai/settings/keys"));
    }

    private static async Task UntilAsync(Func<bool> done)
    {
        for (var i = 0; i < 500 && !done(); i++)
        {
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            await Task.Delay(10);
        }

        done().ShouldBeTrue();
    }

    /// <summary>The test's browser: on OpenRouter's sign-in page it comes back to the local address with the sign-in's state and a code.</summary>
    private sealed class RedirectingBrowser(HttpClient local) : IShellLauncher
    {
        public List<Uri> Opened { get; } = [];

        public void Open(Uri address)
        {
            Opened.Add(address);
            var query = new RedirectQuery().Read(address.PathAndQuery);
            if (query.TryGetValue("callback_url", out var callback))
            {
                _ = Task.Run(() => local.GetAsync(new Uri(new Uri(callback), "?state=" + Uri.EscapeDataString(query["state"]) + "&code=code-1")));
            }
        }

        public void OpenPath(string path)
        {
        }

        public void Reveal(string file)
        {
        }
    }
}
