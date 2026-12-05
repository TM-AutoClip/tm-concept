using System.Net;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Shouldly;
using TMConcept.Core.Chat;
using TMConcept.Core.Keys;
using TMConcept.Core.Models;
using TMConcept.Core.Providers;
using TMConcept.Core.Security;
using TMConcept.Providers.Catalog;
using TMConcept.Providers.Common;
using TMConcept.Providers.OAuth;
using TMConcept.Providers.OpenAICompatible;
using TMConcept.Tests.Documents;
using TMConcept.Tests.Fakes;

namespace TMConcept.Tests.Providers;

/// <summary>
/// Plan 0.1.97: "Connect with OpenRouter" (OAuth PKCE) and OpenRouter's free models, against a fake key exchange only (nothing reaches
/// openrouter.ai). The browser is the test itself: it answers the one-time local address like OpenRouter's redirect would. Code → key, the
/// state check, the ten-minute wait, Cancel, the paste box, that no code, verifier or key reaches a log, the free list and its fallbacks.
/// </summary>
public sealed class OpenRouterSignInTests : IDisposable
{
    private const string NewKey = "sk-or-" + "v1-FAKEfake0123456789abcdefghijKLMNOPqrstuv";

    private static readonly LoopbackPages Pages = new("done", "failed");

    private readonly HttpClient _local = new() { Timeout = TimeSpan.FromSeconds(10) };

    public void Dispose() => _local.Dispose();

    [Fact]
    public async Task TheCodeFromTheBrowserIsExchangedWithItsVerifierAndTheKeyIsSavedAsTheConnectionRow()
    {
        var fake = new FakeHttp().Answer(HttpStatusCode.OK, $$"""{"key":"{{NewKey}}","user_id":"user_1"}""");
        var keys = new FakeApiKeyStore();
        var signIn = Create(fake, keys, TimeProvider.System, out _);
        var browser = new Browser(_local) { Answer = (_, state) => "?state=" + state + "&code=the-code-1" };

        var key = await signIn.SignInAsync("OpenRouter (bağlantı)", Pages, browser, TestContext.Current.CancellationToken);

        key.Id.ShouldBe(OpenRouterKeySignIn.KeyId);
        key.Provider.ShouldBe("openrouter");
        key.Label.ShouldBe("OpenRouter (bağlantı)");
        key.Secret.ShouldBe(NewKey);
        key.LastOkAtUtc.ShouldNotBeNull("the provider made the key a moment ago");
        (await keys.ListAsync("openrouter", CancellationToken.None)).Single().Id.ShouldBe(OpenRouterKeySignIn.KeyId);
        (await signIn.ConnectionAsync(CancellationToken.None)).ShouldNotBeNull();

        // The browser was sent to OpenRouter's page with the local address (localhost: OpenRouter allows any port there), S256 and the state.
        var opened = browser.Opened.ShouldHaveSingleItem();
        browser.Shown.ShouldBe([opened]);
        opened.GetLeftPart(UriPartial.Path).ShouldBe("https://openrouter.ai/auth");
        var query = new RedirectQuery().Read(opened.PathAndQuery);
        new Uri(query["callback_url"]).Host.ShouldBe("localhost");
        query["code_challenge_method"].ShouldBe("S256");
        query["state"].Length.ShouldBeGreaterThan(20);
        query.ShouldNotContainKey("code_verifier");

        var exchange = fake.Requests.ShouldHaveSingleItem();
        exchange.Method.ShouldBe(HttpMethod.Post);
        exchange.Uri.ShouldBe(new Uri("https://openrouter.ai/api/v1/auth/keys"));
        var body = JsonNode.Parse(exchange.Body)!;
        body["code"]!.GetValue<string>().ShouldBe("the-code-1");
        body["code_challenge_method"]!.GetValue<string>().ShouldBe("S256");
        Pkce.Challenge(body["code_verifier"]!.GetValue<string>()).ShouldBe(query["code_challenge"], "the verifier is the one of the challenge");
        exchange.Headers.ShouldNotContainKey("Authorization");
        signIn.Waiting.ShouldBeFalse();

        // Connecting again replaces the same row (never a second one).
        var again = new FakeHttp().Answer(HttpStatusCode.OK, """{"key":"sk-or-""" + """v1-SECONDsecond0123456789abcdefghij"}""");
        var second = Create(again, keys, TimeProvider.System, out _);
        await second.SignInAsync("OpenRouter (bağlantı)", Pages, browser, TestContext.Current.CancellationToken);
        (await keys.ListAsync("openrouter", CancellationToken.None)).ShouldHaveSingleItem().Secret.ShouldBe("sk-or-" + "v1-SECONDsecond0123456789abcdefghij");
    }

    [Fact]
    public async Task AnAnswerWithAnotherStateEndsTheSignInAndNothingIsSent()
    {
        var fake = new FakeHttp();
        var keys = new FakeApiKeyStore();
        var signIn = Create(fake, keys, TimeProvider.System, out _);
        var browser = new Browser(_local) { Answer = (_, _) => "?state=someone-elses&code=stolen" };

        var error = await Should.ThrowAsync<KeySignInException>(() => signIn.SignInAsync("x", Pages, browser, TestContext.Current.CancellationToken));

        error.Code.ShouldBe("state");
        fake.Requests.ShouldBeEmpty("a code of another sign-in is never exchanged");
        (await keys.ListAsync(null, CancellationToken.None)).ShouldBeEmpty();
        signIn.Waiting.ShouldBeFalse();
    }

    // Review of plan 0.1.97: OpenRouter sends no state back when the user denies access (its PKCE docs). The denial ends the wait at once as
    // "denied" (not "state", not a 404 and the ten-minute wait), with or without an error; a code without this sign-in's state is still refused.
    [Fact]
    public async Task ADenialWithoutStateEndsTheWaitAsRefusedAndACodeWithoutStateIsNotTaken()
    {
        foreach (var redirect in new[] { "?error=access_denied", string.Empty })
        {
            var fake = new FakeHttp();
            var keys = new FakeApiKeyStore();
            var signIn = Create(fake, keys, TimeProvider.System, out _);
            var browser = new Browser(_local) { Answer = (_, _) => redirect };

            var error = await Should.ThrowAsync<KeySignInException>(() => signIn.SignInAsync("x", Pages, browser, TestContext.Current.CancellationToken)
                .WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken));

            error.Code.ShouldBe("denied", "the redirect \"" + redirect + "\" is OpenRouter's denial");
            fake.Requests.ShouldBeEmpty();
            (await keys.ListAsync(null, CancellationToken.None)).ShouldBeEmpty();
            signIn.Waiting.ShouldBeFalse();
        }

        var stolen = new FakeHttp();
        var noState = new Browser(_local) { Answer = (_, _) => "?code=stolen" };
        var refused = await Should.ThrowAsync<KeySignInException>(() => Create(stolen, new FakeApiKeyStore(), TimeProvider.System, out _)
            .SignInAsync("x", Pages, noState, TestContext.Current.CancellationToken).WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken));
        refused.Code.ShouldBe("state");
        stolen.Requests.ShouldBeEmpty("a code without this sign-in's state is never exchanged");
    }

    [Fact]
    public async Task TheWaitEndsAfterTenMinutesAndOnCancel()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 5, 20, 0, 0, TimeSpan.Zero));
        var signIn = Create(new FakeHttp(), new FakeApiKeyStore(), clock, out _);
        var browser = new Browser(_local);

        var waiting = signIn.SignInAsync("x", Pages, browser, TestContext.Current.CancellationToken);
        await browser.OpenedOnce.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        signIn.Waiting.ShouldBeTrue();
        clock.Advance(KeySignInBase.BrowserWait - TimeSpan.FromSeconds(1));
        await Task.Delay(50, TestContext.Current.CancellationToken);
        waiting.IsCompleted.ShouldBeFalse("still within the ten minutes");
        clock.Advance(TimeSpan.FromSeconds(1));
        (await Should.ThrowAsync<KeySignInException>(() => waiting)).Code.ShouldBe("timeout");
        signIn.Waiting.ShouldBeFalse();

        using var cancel = new CancellationTokenSource();
        var canceled = new Browser(_local);
        var second = signIn.SignInAsync("x", Pages, canceled, cancel.Token);
        await canceled.OpenedOnce.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        await cancel.CancelAsync();
        await Should.ThrowAsync<OperationCanceledException>(() => second);
        signIn.Waiting.ShouldBeFalse();
        var callback = new Uri(new RedirectQuery().Read(canceled.Opened.Single().PathAndQuery)["callback_url"]);
        await Should.ThrowAsync<HttpRequestException>(() => _local.GetAsync(new Uri(callback, "?state=x&code=late"), TestContext.Current.CancellationToken),
            "the one-time listener is closed");
    }

    [Fact]
    public async Task APastedAddressWithThisStateOrABareCodeIsUsedAndAnotherStateIsNot()
    {
        var fake = new FakeHttp()
            .Answer(HttpStatusCode.OK, $$"""{"key":"{{NewKey}}"}""")
            .Answer(HttpStatusCode.OK, $$"""{"key":"{{NewKey}}"}""");
        var signIn = Create(fake, new FakeApiKeyStore(), TimeProvider.System, out _);
        signIn.Paste("bare-code").ShouldBeFalse("no sign-in waits");

        var browser = new Browser(_local);
        var waiting = signIn.SignInAsync("x", Pages, browser, TestContext.Current.CancellationToken);
        await browser.OpenedOnce.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        var query = new RedirectQuery().Read(browser.Opened.Single().PathAndQuery);
        signIn.Paste(query["callback_url"] + "?state=someone-elses&code=stolen").ShouldBeFalse();
        signIn.Paste("   ").ShouldBeFalse();
        signIn.Paste(query["callback_url"] + "?state=" + Uri.EscapeDataString(query["state"]) + "&code=pasted-1").ShouldBeTrue();
        (await waiting).Secret.ShouldBe(NewKey);
        JsonNode.Parse(fake.Requests[0].Body)!["code"]!.GetValue<string>().ShouldBe("pasted-1");

        var bare = new Browser(_local);
        var second = signIn.SignInAsync("x", Pages, bare, TestContext.Current.CancellationToken);
        await bare.OpenedOnce.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        signIn.Paste("  pasted-2 ").ShouldBeTrue("the code alone, as the user copied it");
        await second;
        JsonNode.Parse(fake.Requests[1].Body)!["code"]!.GetValue<string>().ShouldBe("pasted-2");
    }

    [Fact]
    public async Task AFailedExchangeWritesNoCodeVerifierOrKeyAndDisconnectDeletesTheRow()
    {
        var fake = new FakeHttp()
            .Answer(HttpStatusCode.Forbidden, """{"error":{"message":"Invalid code or code_verifier","code":403}}""")
            .Answer(HttpStatusCode.OK, $$"""{"key":"{{NewKey}}"}""");
        var keys = new FakeApiKeyStore();
        var signIn = Create(fake, keys, TimeProvider.System, out var log);
        var browser = new Browser(_local) { Answer = (_, state) => "?state=" + state + "&code=SECRETCODE42" };

        var error = await Should.ThrowAsync<ProviderException>(() => signIn.SignInAsync("x", Pages, browser, TestContext.Current.CancellationToken));

        error.Code.ShouldBe("forbidden");
        error.Message.ShouldNotContain("SECRETCODE42");
        var verifier = JsonNode.Parse(fake.Requests[0].Body)!["code_verifier"]!.GetValue<string>();
        var line = log.Lines.Single(l => l.Contains("HTTP 403", StringComparison.Ordinal));
        line.ShouldContain(ProviderErrorLog.LeftOut);
        line.ShouldContain("Invalid code or code_verifier", customMessage: "the provider's reason is kept");
        log.All.ShouldNotContain("SECRETCODE42");
        log.All.ShouldNotContain(verifier);
        (await keys.ListAsync(null, CancellationToken.None)).ShouldBeEmpty();

        await signIn.SignInAsync("x", Pages, browser, TestContext.Current.CancellationToken);
        log.All.ShouldNotContain(NewKey);
        log.All.ShouldNotContain("SECRETCODE42");
        (await signIn.DisconnectAsync(CancellationToken.None)).ShouldBeTrue();
        (await keys.ListAsync(null, CancellationToken.None)).ShouldBeEmpty("the row is deleted for good");
        (await signIn.DisconnectAsync(CancellationToken.None)).ShouldBeFalse("nothing left to delete");
        signIn.RevokePage.ShouldBe(new Uri("https://openrouter.ai/settings/keys"));
    }

    [Fact]
    public void TheCodeAndTheVerifierAreMaskedInAFormOrAQueryAndTheVerifierInJson()
    {
        var masked = Redactor.Redact("code=abcCODE123&code_verifier=VERIFIERxyz789&state=s");
        masked.ShouldNotContain("abcCODE123");
        masked.ShouldNotContain("VERIFIERxyz789");
        Redactor.Redact("http://localhost:5000/?state=s&code=abcCODE123").ShouldNotContain("abcCODE123");
        Redactor.Redact("""{"code":"abcCODE123","code_verifier":"VERIFIERxyz789"}""").ShouldNotContain("VERIFIERxyz789");
        Redactor.Redact(NewKey).ShouldNotContain(NewKey);
    }

    [Fact]
    public async Task TheFreeListKeepsOnlyFreeTextModelsAndAFreeModelFallsBackOnlyToFreeOnes()
    {
        var fake = new FakeHttp()
            .Answer(HttpStatusCode.OK, """
                {"data":[
                  {"id":"meta-llama/llama-3.3-70b-instruct:free","architecture":{"input_modalities":["text"],"output_modalities":["text"]}},
                  {"id":"deepseek/deepseek-r1:free"},
                  {"id":"google/gemini-image-preview:free","architecture":{"output_modalities":["image","text"]}},
                  {"id":"qwen/qwen3-coder:free","architecture":{"output_modalities":["text"]}},
                  {"id":"anthropic/claude-sonnet-5.5","architecture":{"output_modalities":["text"]}},
                  {"id":"deepseek/deepseek-r1:free"}
                ]}
                """)
            .Answer(HttpStatusCode.OK, """{"choices":[{"message":{"content":"{}"},"finish_reason":"stop"}],"usage":{"prompt_tokens":1,"completion_tokens":1}}""")
            .Answer(HttpStatusCode.OK, """{"choices":[{"message":{"content":"{}"},"finish_reason":"stop"}],"usage":{"prompt_tokens":1,"completion_tokens":1}}""");
        var http = new ProviderHttp(fake.Transport, NullLogger<ProviderHttp>.Instance);
        var free = await new OpenRouterFreeModels(new ModelListReader(http)).FetchAsync(new ApiKey { Provider = "openrouter", Secret = NewKey }, CancellationToken.None);

        free.ShouldBe(["meta-llama/llama-3.3-70b-instruct:free", "deepseek/deepseek-r1:free", "qwen/qwen3-coder:free"]);
        fake.Requests[0].Uri.ShouldBe(new Uri("https://openrouter.ai/api/v1/models"));
        fake.Requests[0].Headers["Authorization"].ShouldBe("Bearer " + NewKey);

        // The catalog offers them as free-tier chat models and keeps every built-in OpenRouter model (the list only adds).
        var lists = new FakeAccountModelList();
        lists.Set("openrouter", [.. free]);
        var embedded = new EmbeddedModelCatalog();
        var account = new AccountCatalogModels(embedded);
        var added = account.Added(lists.Lists);
        added.Select(m => m.Id).ShouldBe(free, ignoreOrder: true);
        added.ShouldAllBe(m => m.FreeTier && m.Provider == "openrouter" && m.InputUsd == 0m && m.OutputUsd == 0m);
        embedded.All.Where(m => m.Provider == "openrouter").ShouldAllBe(m => account.Offered(m, lists.Lists), "a paid built-in stays offered");

        var provider = new OpenRouterProvider(http, new OpenRouterFreeFallbacks(lists), NullLogger<OpenRouterProvider>.Instance);
        var llama = added.Single(m => m.Id == "meta-llama/llama-3.3-70b-instruct:free");
        await provider.CreateChat(llama, NewKey).SendAsync(new ChatRequest("s", "u"), CancellationToken.None);
        var models = JsonNode.Parse(fake.Requests[1].Body)!["models"]!.AsArray().Select(n => n!.GetValue<string>()).ToList();
        models.ShouldBe(["meta-llama/llama-3.3-70b-instruct:free", "deepseek/deepseek-r1:free", "qwen/qwen3-coder:free"]);
        models.ShouldAllBe(m => m.EndsWith(":free", StringComparison.Ordinal), "a free request never falls back to a paid model");

        var paid = embedded.All.First(m => m.Provider == "openrouter" && m.Capabilities.HasFlag(ModelCapability.Chat));
        await provider.CreateChat(paid, NewKey).SendAsync(new ChatRequest("s", "u"), CancellationToken.None);
        JsonNode.Parse(fake.Requests[2].Body)!.AsObject().ContainsKey("models").ShouldBeFalse("a paid model gets no fallback array");
    }

    private static OpenRouterKeySignIn Create(FakeHttp fake, IApiKeyStore keys, TimeProvider clock, out RecordingLogger<ProviderHttp> log)
    {
        log = new RecordingLogger<ProviderHttp>();
        return new OpenRouterKeySignIn(new ProviderHttp(fake.Transport, log), keys, new LoopbackListenerFactory(new RedirectQuery()), new RedirectQuery(), clock,
            NullLogger<OpenRouterKeySignIn>.Instance);
    }

    /// <summary>
    /// The test's browser: records the address, and (with <see cref="Answer"/>) comes back to the callback address like OpenRouter's redirect,
    /// with the query the test chooses for the sign-in's state.
    /// </summary>
    private sealed class Browser(HttpClient local) : IKeySignInBrowser
    {
        public List<Uri> Opened { get; } = [];

        public List<Uri> Shown { get; } = [];

        public TaskCompletionSource OpenedOnce { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Func<Uri, string, string>? Answer { get; init; }

        public void Show(Uri address) => Shown.Add(address);

        public bool Open(Uri address)
        {
            Opened.Add(address);
            if (Answer is { } answer)
            {
                var query = new RedirectQuery().Read(address.PathAndQuery);
                var callback = new Uri(query["callback_url"]);
                _ = Task.Run(() => local.GetAsync(new Uri(callback, answer(callback, Uri.EscapeDataString(query["state"])))));
            }

            OpenedOnce.TrySetResult();
            return true;
        }
    }
}
