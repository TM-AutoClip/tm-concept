using System.Net;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using TMConcept.Core.Chat;
using TMConcept.Core.Costs;
using TMConcept.Core.Models;
using TMConcept.Core.Providers;
using TMConcept.Providers.Anthropic;
using TMConcept.Providers.Catalog;
using TMConcept.Providers.Common;
using TMConcept.Providers.Fal;
using TMConcept.Providers.OpenAICompatible;

namespace TMConcept.Tests.Providers;

public sealed class ProviderTests
{
    private const string Key = "fake-test-key-0123456789abcdefghij";

    private const string Stream = """
        event: message_start
        data: {"type":"message_start","message":{"usage":{"input_tokens":120,"cache_read_input_tokens":3000,"cache_creation_input_tokens":0,"output_tokens":1}}}

        event: content_block_start
        data: {"type":"content_block_start","index":0,"content_block":{"type":"text","text":""}}

        event: content_block_delta
        data: {"type":"content_block_delta","index":0,"delta":{"type":"text_delta","text":"{\"konseptler\":"}}

        event: content_block_delta
        data: {"type":"content_block_delta","index":0,"delta":{"type":"text_delta","text":"[]}"}}

        event: message_delta
        data: {"type":"message_delta","delta":{"stop_reason":"end_turn"},"usage":{"output_tokens":42}}

        event: message_stop
        data: {"type":"message_stop"}

        """;

    private static readonly EmbeddedModelCatalog Catalog = new();

    // The app's terms classes (what the catalog's terms codes mean).
    private static readonly ModelTermsCatalog Terms = new([new NvidiaTrialModelTerms(), new GeminiFreeTierModelTerms()]);

    private static ProviderHttp Http(FakeHttp fake) => new(fake.Transport, NullLogger<ProviderHttp>.Instance);

    [Fact]
    public async Task AnthropicSendsTheKeyOnlyToItsOwnAddressAndParsesTheStream()
    {
        var fake = new FakeHttp().Answer(HttpStatusCode.OK, Stream, "text/event-stream");
        var provider = new AnthropicProvider(Http(fake), NullLogger<AnthropicProvider>.Instance);
        var client = provider.CreateChat(Catalog.Find("anthropic", "claude-sonnet-5-5")!, Key);

        var answer = await client.SendAsync(new ChatRequest("system text", "user text", CacheSystem: true, Schema: new JsonObject { ["type"] = "object" }, Effort: "medium"), CancellationToken.None);

        answer.Text.ShouldBe("{\"konseptler\":[]}");
        answer.Usage.ShouldBe(new ChatUsage(120, 3000, 0, 42));
        var request = fake.Requests.Single();
        request.Uri.ShouldBe(new Uri("https://api.anthropic.com/v1/messages"));
        request.Headers["x-api-key"].ShouldBe(Key);
        request.Headers["anthropic-version"].ShouldBe(AnthropicProvider.ApiVersion);
        var body = JsonNode.Parse(request.Body)!;
        body["system"]![0]!["cache_control"]!["type"]!.ToString().ShouldBe("ephemeral");
        body["output_config"]!["format"]!["type"]!.ToString().ShouldBe("json_schema");
        body["output_config"]!["effort"]!.ToString().ShouldBe("medium");
        body["temperature"].ShouldBeNull();
        body["stream"]!.GetValue<bool>().ShouldBeTrue();
    }

    [Fact]
    public async Task AutomaticEffortSendsNoEffortParameter()
    {
        var fake = new FakeHttp().Answer(HttpStatusCode.OK, Stream, "text/event-stream");
        var provider = new AnthropicProvider(Http(fake), NullLogger<AnthropicProvider>.Instance);
        var client = provider.CreateChat(Catalog.Find("anthropic", "claude-sonnet-5-5")!, Key);

        await client.SendAsync(new ChatRequest("system text", "user text", Effort: string.Empty), CancellationToken.None);

        var body = JsonNode.Parse(fake.Requests.Single().Body)!;
        (body["output_config"]?["effort"]).ShouldBeNull();
        body.ToJsonString().ShouldNotContain("effort");
    }

    [Fact]
    public async Task ACutOffAnswerIsAnErrorThatKeepsTheBilledUsage()
    {
        var cut = Stream.Replace("end_turn", "max_tokens", StringComparison.Ordinal);
        var fake = new FakeHttp().Answer(HttpStatusCode.OK, cut, "text/event-stream");
        var provider = new AnthropicProvider(Http(fake), NullLogger<AnthropicProvider>.Instance);
        var client = provider.CreateChat(Catalog.Find("anthropic", "claude-haiku-5-5")!, Key);

        var error = await Should.ThrowAsync<ProviderException>(() => client.SendAsync(new ChatRequest("s", "u"), CancellationToken.None));

        error.Code.ShouldBe("truncated");
        error.ChargedUsage!.Output.ShouldBe(42);
        error.PartialText.ShouldBe("{\"konseptler\":[]}");
    }

    [Fact]
    public async Task OpenRouterErrorInsideA200IsAFailureWithItsStatus()
    {
        var fake = new FakeHttp().Answer(HttpStatusCode.OK, """{"error":{"code":429,"message":"upstream rate limited"},"usage":{"prompt_tokens":0}}""");
        var provider = new OpenRouterProvider(Http(fake), new OpenRouterFreeFallbacks(new TMConcept.Tests.Fakes.FakeAccountModelList()), NullLogger<OpenRouterProvider>.Instance);
        var client = provider.CreateChat(Catalog.All.First(m => m.Provider == "openrouter" && m.Capabilities.HasFlag(ModelCapability.Chat)), Key);

        var error = await Should.ThrowAsync<ProviderException>(() => client.SendAsync(new ChatRequest("s", "u"), CancellationToken.None));

        error.Code.ShouldBe("rate");
        error.Message.ShouldContain("upstream rate limited");
    }

    [Fact]
    public async Task FinishReasonErrorAndMissingChoicesAreFailuresWithTheBilledUsage()
    {
        var fake = new FakeHttp()
            .Answer(HttpStatusCode.OK, """
                {"choices":[{"message":{"content":"half"},"finish_reason":"error","error":{"code":502,"message":"provider died"}}],
                 "usage":{"prompt_tokens":100,"completion_tokens":20}}
                """)
            .Answer(HttpStatusCode.OK, """{"choices":[],"usage":{"prompt_tokens":100,"completion_tokens":0}}""")
            .Answer(HttpStatusCode.OK, """{"choices":[{"message":{"content":"[{"},"finish_reason":"length"}],"usage":{"prompt_tokens":10,"completion_tokens":9}}""");
        var provider = new OpenRouterProvider(Http(fake), new OpenRouterFreeFallbacks(new TMConcept.Tests.Fakes.FakeAccountModelList()), NullLogger<OpenRouterProvider>.Instance);
        var client = provider.CreateChat(Catalog.All.First(m => m.Provider == "openrouter" && m.Capabilities.HasFlag(ModelCapability.Chat)), Key);

        var failed = await Should.ThrowAsync<ProviderException>(() => client.SendAsync(new ChatRequest("s", "u"), CancellationToken.None));
        failed.Code.ShouldBe("busy");
        failed.ChargedUsage!.Output.ShouldBe(20);

        var empty = await Should.ThrowAsync<ProviderException>(() => client.SendAsync(new ChatRequest("s", "u"), CancellationToken.None));
        empty.Code.ShouldBe("incomplete");

        var cut = await Should.ThrowAsync<ProviderException>(() => client.SendAsync(new ChatRequest("s", "u"), CancellationToken.None));
        cut.Code.ShouldBe("truncated");
        cut.PartialText.ShouldBe("[{");
    }

    [Fact]
    public async Task A429IsRetriedOnceAfterTheWaitTheProviderAsks()
    {
        var fake = new FakeHttp()
            .Answer(HttpStatusCode.TooManyRequests, """{"error":{"message":"slow down"}}""", edit: r => r.Headers.RetryAfter = new(TimeSpan.FromSeconds(3)))
            .Answer(HttpStatusCode.OK, """{"data":[]}""");
        var provider = new OpenAIProvider(Http(fake), NullLogger<OpenAIProvider>.Instance);

        var result = await provider.TestAsync(Key, CancellationToken.None);

        result.Ok.ShouldBeTrue();
        fake.Requests.Count.ShouldBe(2);
        fake.Delays.ShouldBe([TimeSpan.FromSeconds(3)]);
    }

    [Fact]
    public async Task ASecond429IsNotRetried()
    {
        var fake = new FakeHttp()
            .Answer(HttpStatusCode.TooManyRequests, "{}")
            .Answer(HttpStatusCode.TooManyRequests, "{}");
        var provider = new OpenAIProvider(Http(fake), NullLogger<OpenAIProvider>.Instance);

        var result = await provider.TestAsync(Key, CancellationToken.None);

        result.Ok.ShouldBeFalse();
        result.Code.ShouldBe("rate");
        fake.Requests.Count.ShouldBe(2);
    }

    // 1 Dec 2026 (plan G3/G4): a failed answer's line names the model and carries the waiting and limit headers, never the key.
    [Fact]
    public async Task AFailedChatLogsItsModelAndItsLimitHeaders()
    {
        var fake = new FakeHttp()
            .Answer(HttpStatusCode.TooManyRequests, """{"error":{"message":"slow down"}}""", edit: r =>
            {
                r.Headers.RetryAfter = new(TimeSpan.FromSeconds(120));
                r.Headers.Add("x-ratelimit-remaining-requests", "0");
                r.Headers.Add("x-ratelimit-reset-requests", "2m");
                r.Headers.Add("set-cookie", "session=never-logged");
            });
        var log = new TMConcept.Tests.Documents.RecordingLogger<ProviderHttp>();
        var provider = new OpenAIProvider(new ProviderHttp(fake.Transport, log), NullLogger<OpenAIProvider>.Instance);
        var model = Catalog.All.First(m => m.Provider == "openai" && m.Capabilities.HasFlag(ModelCapability.Chat));
        var client = provider.CreateChat(model, Key);

        var error = await Should.ThrowAsync<ProviderException>(() => client.SendAsync(new ChatRequest("s", "u"), CancellationToken.None));

        error.Code.ShouldBe("rate");
        log.All.ShouldContain("[" + model.Id + "]");
        log.All.ShouldContain("OpenAI " + model.Id + ": HTTP 429 (rate)");
        log.All.ShouldContain("retry-after=120");
        log.All.ShouldContain("x-ratelimit-remaining-requests=0");
        log.All.ShouldContain("x-ratelimit-reset-requests=2m");
        log.All.ShouldNotContain("never-logged");
        log.All.ShouldNotContain(Key);
    }

    // 1 Dec 2026 (plan G2): the request id comes from the headers the provider names.
    [Fact]
    public async Task TheRequestIdIsReadFromTheProvidersOwnHeaders()
    {
        var fake = new FakeHttp().Answer(HttpStatusCode.BadGateway, "{}", edit: r => r.Headers.Add("x-own-id", "abc-123"));
        var call = new ProviderCall("Own", "own-model", ["x-own-id"], new StandardErrorReader());

        var error = await Should.ThrowAsync<ProviderException>(() => Http(fake).SendAsync(() => new HttpRequestMessage(HttpMethod.Get, "https://own.example/x"),
            call, Key, CancellationToken.None));

        error.RequestId.ShouldBe("abc-123");
        error.Code.ShouldBe("busy");
        ProviderHttp.Named("Own").RequestIdHeaders.ShouldBe(ProviderHeaders.RequestIdDefaults);
    }

    // 0.1.75: every failed status becomes its error kind through a ProviderCall too, with the reader's detail and the model on the line.
    [Theory]
    [InlineData(HttpStatusCode.BadRequest, """{"error":{"message":"bad field"}}""", "bad_request")]
    [InlineData(HttpStatusCode.BadRequest, """{"error":{"message":"Your credit balance is too low"}}""", "billing")]
    [InlineData(HttpStatusCode.Unauthorized, """{"error":{"message":"invalid key"}}""", "auth")]
    [InlineData(HttpStatusCode.PaymentRequired, """{"detail":"pay"}""", "billing")]
    [InlineData(HttpStatusCode.Forbidden, """{"message":"no"}""", "forbidden")]
    [InlineData(HttpStatusCode.NotFound, """{"error":"no such model"}""", "model")]
    [InlineData(HttpStatusCode.NotFound, """{"error":{"message":"Function 'abc': Not found for account 'xyz'"}}""", "no_access")]
    [InlineData(HttpStatusCode.RequestEntityTooLarge, "too big", "too_large")]
    [InlineData(HttpStatusCode.TooManyRequests, """{"error":{"message":"slow down"}}""", "rate")]
    [InlineData(HttpStatusCode.InternalServerError, "oops", "busy")]
    [InlineData(HttpStatusCode.ServiceUnavailable, "", "busy")]
    [InlineData((HttpStatusCode)418, "teapot", "http")]
    public async Task AFailedCallGetsItsErrorKind(HttpStatusCode status, string body, string code)
    {
        // A wait over a minute: the 429 is not tried again, so one answer is enough.
        var fake = new FakeHttp().Answer(status, body, edit: r => r.Headers.RetryAfter = new(TimeSpan.FromSeconds(120)));
        var log = new TMConcept.Tests.Documents.RecordingLogger<ProviderHttp>();
        var call = new ProviderCall("Own", "own-model", ProviderHeaders.RequestIdDefaults, new StandardErrorReader());

        var error = await Should.ThrowAsync<ProviderException>(() => new ProviderHttp(fake.Transport, log).SendAsync(
            () => new HttpRequestMessage(HttpMethod.Post, "https://own.example/v1/chat"), call, Key, CancellationToken.None));

        error.Code.ShouldBe(code);
        log.All.ShouldContain("Own own-model: HTTP " + ((int)status).ToString(System.Globalization.CultureInfo.InvariantCulture) + " (" + code + ")");
        log.All.ShouldNotContain(Key);
    }

    // 1 Dec 2026 (plan G5): OpenRouter's upstream message under error.metadata reaches the message; other providers read the plain shapes.
    [Fact]
    public async Task OpenRoutersUpstreamErrorIsReadFromItsMetadata()
    {
        const string Body = """{"error":{"code":502,"message":"Provider returned error","metadata":{"provider_name":"Upstream AI","raw":"model overloaded, try later"}}}""";
        var fake = new FakeHttp().Answer(HttpStatusCode.OK, Body.Replace("{\"error\"", "{\"usage\":{\"prompt_tokens\":0},\"error\"", StringComparison.Ordinal));
        var provider = new OpenRouterProvider(Http(fake), new OpenRouterFreeFallbacks(new TMConcept.Tests.Fakes.FakeAccountModelList()), NullLogger<OpenRouterProvider>.Instance);
        var client = provider.CreateChat(Catalog.All.First(m => m.Provider == "openrouter" && m.Capabilities.HasFlag(ModelCapability.Chat)), Key);

        var error = await Should.ThrowAsync<ProviderException>(() => client.SendAsync(new ChatRequest("s", "u"), CancellationToken.None));

        error.Message.ShouldContain("Provider returned error");
        error.Message.ShouldContain("upstream Upstream AI: model overloaded, try later");
        new StandardErrorReader().Detail(Body).ShouldBe("Provider returned error");
        new OpenRouterErrorReader().Detail("""{"error":{"message":"plain"}}""").ShouldBe("plain");
        new OpenRouterErrorReader().Detail("not json").ShouldBe("not json");
    }

    // 0.1.75 review: a 200 with finish_reason "error" carries its error in choices[0].error; only that object is the detail, so OpenRouter's
    // upstream metadata is read and the answer's id and partial text never stand in the message.
    [Fact]
    public async Task AFinishReasonErrorReadsTheChoicesErrorAndItsMetadata()
    {
        var fake = new FakeHttp().Answer(HttpStatusCode.OK, """
            {"id":"gen-secret-partial","choices":[{"message":{"content":"partial text"},"finish_reason":"error",
             "error":{"code":502,"message":"Provider returned error","metadata":{"provider_name":"Upstream AI","raw":"stream reset"}}}],
             "usage":{"prompt_tokens":10,"completion_tokens":3}}
            """);
        var provider = new OpenRouterProvider(Http(fake), new OpenRouterFreeFallbacks(new TMConcept.Tests.Fakes.FakeAccountModelList()), NullLogger<OpenRouterProvider>.Instance);
        var client = provider.CreateChat(Catalog.All.First(m => m.Provider == "openrouter" && m.Capabilities.HasFlag(ModelCapability.Chat)), Key);

        var error = await Should.ThrowAsync<ProviderException>(() => client.SendAsync(new ChatRequest("s", "u"), CancellationToken.None));

        error.Code.ShouldBe("busy");
        error.Message.ShouldContain("Provider returned error (upstream Upstream AI: stream reset)");
        error.Message.ShouldNotContain("gen-secret-partial");
        error.Message.ShouldNotContain("partial text");
        error.ChargedUsage!.Output.ShouldBe(3);
    }

    [Fact]
    public async Task AFailureNeverCarriesTheKey()
    {
        var fake = new FakeHttp().Answer(HttpStatusCode.Unauthorized, $$$"""{"error":{"message":"invalid x-api-key {{{Key}}}"}}""");
        var provider = new AnthropicProvider(Http(fake), NullLogger<AnthropicProvider>.Instance);

        var result = await provider.TestAsync(Key, CancellationToken.None);

        result.Ok.ShouldBeFalse();
        result.Code.ShouldBe("auth");
        result.Detail.ShouldNotContain(Key);
        result.Detail.ShouldContain("invalid x-api-key");
    }

    [Fact]
    public async Task FalSavesTheKeyUntestedWithoutARequest()
    {
        var fake = new FakeHttp();
        var provider = new FalProvider(Http(fake), NullLogger<FalProvider>.Instance);

        var result = await provider.TestAsync(Key, CancellationToken.None);

        result.Code.ShouldBe("untested");
        fake.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task OpenRouterReportsTheExactCostWhichWinsOverThePriceTable()
    {
        var fake = new FakeHttp().Answer(HttpStatusCode.OK, """
            {"choices":[{"message":{"content":"{}"},"finish_reason":"stop"}],
             "usage":{"prompt_tokens":1000,"completion_tokens":200,"prompt_tokens_details":{"cached_tokens":400},"cost":0.0123}}
            """);
        var provider = new OpenRouterProvider(Http(fake), new OpenRouterFreeFallbacks(new TMConcept.Tests.Fakes.FakeAccountModelList()), NullLogger<OpenRouterProvider>.Instance);
        var model = Catalog.All.First(m => m.Provider == "openrouter" && m.Capabilities.HasFlag(ModelCapability.Chat));
        var client = provider.CreateChat(model, Key);

        var answer = await client.SendAsync(new ChatRequest("s", "u"), CancellationToken.None);

        answer.ReportedCostUsd.ShouldBe(0.0123m);
        answer.Usage.ShouldBe(new ChatUsage(600, 400, 0, 200));
        new CostCalculator().Exact(model, answer.Usage, answer.ReportedCostUsd).ShouldBe(0.0123m);
        fake.Requests.Single().Uri.Host.ShouldBe("openrouter.ai");
        fake.Requests.Single().Headers["Authorization"].ShouldBe("Bearer " + Key);
        JsonNode.Parse(fake.Requests.Single().Body)!["usage"]!["include"]!.GetValue<bool>().ShouldBeTrue();
    }

    [Fact]
    public void EveryProviderHasItsOwnFixedHttpsAddressAndCatalog()
    {
        var http = Http(new FakeHttp());
        IProvider[] providers =
        [
            new AnthropicProvider(http, NullLogger<AnthropicProvider>.Instance),
            new OpenAIProvider(http, NullLogger<OpenAIProvider>.Instance),
            new OpenRouterProvider(http, new OpenRouterFreeFallbacks(new TMConcept.Tests.Fakes.FakeAccountModelList()), NullLogger<OpenRouterProvider>.Instance),
            new ZaiProvider(http, NullLogger<ZaiProvider>.Instance),
            new MistralProvider(http, NullLogger<MistralProvider>.Instance),
            new DeepSeekProvider(http, NullLogger<DeepSeekProvider>.Instance),
            new NvidiaProvider(http, new ModelListReader(http), NullLogger<NvidiaProvider>.Instance),
            new FalProvider(http, NullLogger<FalProvider>.Instance),
        ];

        providers.Select(p => p.Code).Distinct().Count().ShouldBe(providers.Length);
        foreach (var provider in providers)
        {
            provider.Address.Scheme.ShouldBe("https");
            provider.KeyPage.Scheme.ShouldBe("https");
            Catalog.All.Count(m => m.Provider == provider.Code).ShouldBeGreaterThan(0, provider.Code);
        }
    }

    [Fact]
    public void TheCatalogPricesEveryModel()
    {
        Catalog.All.Count.ShouldBeGreaterThan(10);
        foreach (var model in Catalog.All.Where(m => m.Provider != ModelProviders.Local))
        {
            model.PricedOn.ShouldNotBeNullOrEmpty();
            var priced = model.InputUsd > 0 || model.OutputUsd > 0 || model.ImageUsd > 0 || model.SpeechUsdPerMillionCharacters > 0
                || model.MusicUsdPerPiece > 0 || model.MusicUsdPerMinute > 0;
            if (model.FreeTier)
            {
                // Plan 0.1.96: a free (trial) model costs nothing, and says under which terms (NVIDIA's API trial). Plan 0.1.98: a free tier whose
                // terms say the same model is also paid with a billed key (the Gemini API) carries the price that key pays.
                model.Terms.ShouldNotBeNullOrEmpty(model.Provider + "/" + model.Id);
                var terms = Terms.Of(model).ShouldNotBeNull(model.Provider + "/" + model.Id + ": " + model.Terms);
                priced.ShouldBe(terms.AlsoPaid, model.Provider + "/" + model.Id + (terms.AlsoPaid ? " is also paid" : " is free"));
                continue;
            }

            priced.ShouldBeTrue(model.Provider + "/" + model.Id);
        }
    }

    [Fact]
    public void ExactCostUsesCachePricesAndTheLongContextPrice()
    {
        var costs = new CostCalculator();
        var sonnet = Catalog.Find("anthropic", "claude-sonnet-5-5")!;
        costs.Exact(sonnet, new ChatUsage(1_000_000, 0, 0, 0)).ShouldBe(2.00m);
        costs.Exact(sonnet, new ChatUsage(0, 1_000_000, 0, 100_000)).ShouldBe(0.20m + 1.00m);

        var haiku = Catalog.Find("anthropic", "claude-haiku-5-5")!;
        costs.Exact(haiku, new ChatUsage(50_000, 0, 0, 0)).ShouldBe(0.005m);
        costs.Exact(haiku, new ChatUsage(200_000, 0, 0, 0)).ShouldBe(0.10m);
    }
}
