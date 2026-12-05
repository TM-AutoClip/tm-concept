using System.Net;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using TMConcept.Core.Chat;
using TMConcept.Core.Keys;
using TMConcept.Core.Models;
using TMConcept.Core.Providers;
using TMConcept.Providers.Catalog;
using TMConcept.Providers.Common;
using TMConcept.Providers.OpenAICompatible;

namespace TMConcept.Tests.Providers;

/// <summary>
/// Plan 0.1.96: NVIDIA's API with the user's own key, against a fake server only (no request ever reaches NVIDIA): the chat request's shape,
/// the model list of <c>GET /v1/models</c> and what the catalog offers from it, the trial's 429, "not found for account" and the masked key.
/// </summary>
public sealed class NvidiaProviderTests
{
    private const string Key = "nvapi-FAKEfake0123456789abcdefghijKLMNOP";

    private const string ModelList = """
        {"object":"list","data":[
          {"id":"z-ai/glm-5.3-flash","object":"model","owned_by":"z-ai"},
          {"id":"meta/llama-3.3-70b-instruct","object":"model","owned_by":"meta"},
          {"id":"meta/llama-3.3-70b-instruct","object":"model","owned_by":"meta"},
          {"id":"nvidia/nv-embedqa-e5-v5","object":"model","owned_by":"nvidia"},
          {"id":"nvidia/llama-3.1-nemoguard-8b-content-safety","object":"model","owned_by":"nvidia"},
          {"id":"","object":"model"},
          {"object":"model"}
        ]}
        """;

    private static readonly EmbeddedModelCatalog Catalog = new();

    private static (NvidiaProvider Provider, FakeHttp Fake, TMConcept.Tests.Documents.RecordingLogger<ProviderHttp> Log) Create(FakeHttp fake)
    {
        var log = new TMConcept.Tests.Documents.RecordingLogger<ProviderHttp>();
        var http = new ProviderHttp(fake.Transport, log);
        return (new NvidiaProvider(http, new ModelListReader(http), NullLogger<NvidiaProvider>.Instance), fake, log);
    }

    [Fact]
    public async Task AChatGoesToNvidiasAddressWithTheBearerKeyAndAsksForAJsonObject()
    {
        var (provider, fake, _) = Create(new FakeHttp().Answer(HttpStatusCode.OK, """
            {"choices":[{"message":{"content":"{\"ok\":true}"},"finish_reason":"stop"}],"usage":{"prompt_tokens":10,"completion_tokens":5}}
            """));
        var model = Catalog.Find(NvidiaProvider.ProviderCode, "z-ai/glm-5.3-flash").ShouldNotBeNull();

        var answer = await provider.CreateChat(model, Key).SendAsync(new ChatRequest("system", "user", Schema: new JsonObject { ["type"] = "object" }),
            CancellationToken.None);

        answer.Text.ShouldBe("{\"ok\":true}");
        var request = fake.Requests.Single();
        request.Uri.ShouldBe(new Uri("https://integrate.api.nvidia.com/v1/chat/completions"));
        request.Headers["Authorization"].ShouldBe("Bearer " + Key);
        var body = JsonNode.Parse(request.Body)!;
        body["model"]!.ToString().ShouldBe("z-ai/glm-5.3-flash");
        body["response_format"]!["type"]!.ToString().ShouldBe("json_object", "the listed models come from many makers; not all take a schema");
        provider.Name.ShouldBe("NVIDIA API (build.nvidia.com)");
        provider.Address.ShouldBe(new Uri("https://integrate.api.nvidia.com/v1/"));
    }

    [Fact]
    public async Task TheModelListIsReadFromV1ModelsWithoutDuplicatesOrEmptyIds()
    {
        var (provider, fake, _) = Create(new FakeHttp().Answer(HttpStatusCode.OK, ModelList).Answer(HttpStatusCode.OK, """{"object":"list"}"""));
        IAccountModelSource source = provider;
        var key = new ApiKey { Provider = NvidiaProvider.ProviderCode, Secret = Key };

        var ids = await source.FetchAsync(key, CancellationToken.None);

        source.Provider.ShouldBe("nvidia");
        ids.ShouldBe(["z-ai/glm-5.3-flash", "meta/llama-3.3-70b-instruct", "nvidia/nv-embedqa-e5-v5", "nvidia/llama-3.1-nemoguard-8b-content-safety"]);
        fake.Requests[0].Method.ShouldBe(HttpMethod.Get);
        fake.Requests[0].Uri.ShouldBe(new Uri("https://integrate.api.nvidia.com/v1/models"));
        fake.Requests[0].Headers["Authorization"].ShouldBe("Bearer " + Key);
        (await Should.ThrowAsync<ProviderException>(() => source.FetchAsync(key, CancellationToken.None))).Code.ShouldBe("http", "an answer without the list");
    }

    [Fact]
    public async Task TheTrialLimitSaysItsOwnCodeAfterTheOneRetry()
    {
        var (provider, fake, log) = Create(new FakeHttp()
            .Answer(HttpStatusCode.TooManyRequests, """{"status":429,"title":"Too Many Requests"}""", edit: r => r.Headers.RetryAfter = new(TimeSpan.FromSeconds(2)))
            .Answer(HttpStatusCode.TooManyRequests, """{"status":429,"title":"Too Many Requests"}"""));
        var model = Catalog.Find(NvidiaProvider.ProviderCode, "z-ai/glm-5.3-flash")!;

        var error = await Should.ThrowAsync<ProviderException>(() => provider.CreateChat(model, Key).SendAsync(new ChatRequest("s", "u"), CancellationToken.None));

        error.Code.ShouldBe("rate.nvidia");
        error.Status.ShouldBe(429);
        fake.Requests.Count.ShouldBe(2);
        fake.Delays.ShouldBe([TimeSpan.FromSeconds(2)]);
        log.All.ShouldContain("HTTP 429 (rate.nvidia)");
    }

    [Fact]
    public async Task NotFoundForAccountIsNoAccessWithTheNvcfRequestIdAndAPlain404IsAMissingModel()
    {
        const string problem = """
            {"type":"urn:nvcf-worker-service:problem-details:not-found","title":"Not Found","status":404,
             "detail":"Function 'abc123': Not found for account 'acct-9'","instance":"/v2/nvcf/pexec/functions/abc123"}
            """;
        var (provider, _, log) = Create(new FakeHttp()
            .Answer(HttpStatusCode.NotFound, problem, "application/problem+json", r => r.Headers.Add("NVCF-REQID", "req-777"))
            .Answer(HttpStatusCode.NotFound, """{"error":{"message":"model gone, key """ + Key + """ "}}"""));
        var model = Catalog.Find(NvidiaProvider.ProviderCode, "z-ai/glm-5.3-flash")!;
        var client = provider.CreateChat(model, Key);

        var noAccess = await Should.ThrowAsync<ProviderException>(() => client.SendAsync(new ChatRequest("s", "u"), CancellationToken.None));
        var missing = await Should.ThrowAsync<ProviderException>(() => client.SendAsync(new ChatRequest("s", "u"), CancellationToken.None));

        noAccess.Code.ShouldBe("no_access");
        noAccess.IsNoAccess.ShouldBeTrue();
        noAccess.RequestId.ShouldBe("req-777");
        noAccess.Message.ShouldContain("Not found for account");
        missing.Code.ShouldBe("model");
        missing.Message.ShouldNotContain(Key);
        log.All.ShouldContain("request req-777");
        log.All.Contains(Key, StringComparison.Ordinal).ShouldBeFalse("the nvapi- key is masked in every line");
        log.All.ShouldNotContain("FAKEfake0123456789");
    }

    [Fact]
    public void TheCatalogOffersTheListedModelsByTheFilesTemplateAndHidesWhatTheKeyCannotCall()
    {
        var embedded = new EmbeddedModelCatalog();
        var lists = new Fakes.FakeAccountModelList();
        var catalog = new MergedModelCatalog(embedded, new TMConcept.Core.Endpoints.EndpointRegistry(new MemoryEndpointStore(),
                NullLogger<TMConcept.Core.Endpoints.EndpointRegistry>.Instance),
            new TMConcept.Core.AppOllama.AppModelRegistry(new TMConcept.Core.AppOllama.AppModelStore(new TMConcept.Core.AppOllama.AppOllamaLayout("m", "h")),
                AppModels.Set, AppModels.Advisor, NullLogger<TMConcept.Core.AppOllama.AppModelRegistry>.Instance),
            lists, new AccountCatalogModels(embedded));
        var others = catalog.All.Count(m => m.Provider != NvidiaProvider.ProviderCode);
        catalog.With(ModelCapability.Chat).Where(m => m.Provider == "nvidia").Select(m => m.Id).ShouldBe(["z-ai/glm-5.3-flash"], "before a list: the file's models");

        lists.Set("nvidia", "z-ai/glm-5.3-flash", "meta/llama-3.3-70b-instruct", "nvidia/nv-embedqa-e5-v5", "nvidia/llama-3.1-nemoguard-8b-content-safety");

        var offered = catalog.With(ModelCapability.Chat).Where(m => m.Provider == "nvidia").ToList();
        offered.Select(m => m.Id).ShouldBe(["z-ai/glm-5.3-flash", "meta/llama-3.3-70b-instruct"], ignoreOrder: true, "embedding and safety models are skipped");
        var glm = offered.Single(m => m.Id == "z-ai/glm-5.3-flash");
        glm.ContextTokens.ShouldBe(1_000_000, "a known model keeps the file's facts");
        glm.Capabilities.HasFlag(ModelCapability.Vision).ShouldBeTrue();
        var llama = catalog.Find("nvidia", "meta/llama-3.3-70b-instruct").ShouldNotBeNull();
        llama.Name.ShouldBe("meta/llama-3.3-70b-instruct (NVIDIA)");
        llama.Capabilities.ShouldBe(ModelCapability.Chat);
        llama.Terms.ShouldBe(NvidiaTrialModelTerms.TermsCode);
        llama.FreeTier.ShouldBeTrue();
        (llama.InputUsd + llama.OutputUsd).ShouldBe(0m);
        llama.Origin.ShouldBe(ModelOrigin.Online);

        lists.Set("nvidia", "meta/llama-3.3-70b-instruct");

        catalog.All.Where(m => m.Provider == "nvidia").Select(m => m.Id).ShouldBe(["meta/llama-3.3-70b-instruct"], "the key cannot call the file's model");
        catalog.Find("nvidia", "z-ai/glm-5.3-flash").ShouldNotBeNull("a saved choice is still found and says what happened");
        catalog.All.Count(m => m.Provider != NvidiaProvider.ProviderCode).ShouldBe(others, "no other provider changes");
    }

    [Fact]
    public async Task TheLibraryKeepsTheLastListWhenAReadFailsAndReadsNothingWithoutAKey()
    {
        var (provider, _, _) = Create(new FakeHttp().Answer(HttpStatusCode.OK, ModelList).Answer(HttpStatusCode.Unauthorized, """{"status":401,"title":"Unauthorized"}"""));
        var cache = new MemoryModelCache();
        var key = new ApiKey { Provider = "nvidia", Secret = Key };
        var log = new TMConcept.Tests.Documents.RecordingLogger<AccountModelLibrary>();
        var library = new AccountModelLibrary(cache, [provider], new Fakes.FakeApiKeyStore(key), TimeProvider.System, log);
        var changed = new List<string>();
        library.Changed += (_, p) => changed.Add(p);

        (await library.RefreshAsync("nvidia", CancellationToken.None)).Count.ShouldBe(4);
        var failed = await library.RefreshAsync("nvidia", CancellationToken.None);

        failed.Ok.ShouldBeFalse();
        failed.Code.ShouldBe("auth");
        library.Lists["nvidia"].Count.ShouldBe(4, "a failed read keeps the last list");
        cache.Saved["nvidia"].Count.ShouldBe(4);
        changed.ShouldBe(["nvidia"]);
        log.Lines.ShouldContain(l => l.StartsWith("Warning:", StringComparison.Ordinal) && l.Contains("could not be read", StringComparison.Ordinal));
        library.Supports("nvidia").ShouldBeTrue();
        (await library.RefreshAsync("openai", CancellationToken.None)).Code.ShouldBe("provider");

        var empty = new AccountModelLibrary(new MemoryModelCache(), [provider], new Fakes.FakeApiKeyStore(), TimeProvider.System,
            NullLogger<AccountModelLibrary>.Instance);
        (await empty.RefreshAsync("nvidia", CancellationToken.None)).Code.ShouldBe("key");

        // The next run starts with the saved list, without a request.
        var next = new AccountModelLibrary(cache, [provider], new Fakes.FakeApiKeyStore(key), TimeProvider.System, NullLogger<AccountModelLibrary>.Instance);
        await next.LoadAsync(CancellationToken.None);
        next.Lists["nvidia"].ShouldContain("meta/llama-3.3-70b-instruct");
    }

    private sealed class MemoryModelCache : IAccountModelCache
    {
        public Dictionary<string, IReadOnlyList<string>> Saved { get; } = [];

        public Task<IReadOnlyList<string>?> GetAsync(string provider, CancellationToken cancellationToken) =>
            Task.FromResult(Saved.GetValueOrDefault(provider));

        public Task SaveAsync(string provider, IReadOnlyList<string> ids, CancellationToken cancellationToken)
        {
            Saved[provider] = ids;
            return Task.CompletedTask;
        }
    }
}
