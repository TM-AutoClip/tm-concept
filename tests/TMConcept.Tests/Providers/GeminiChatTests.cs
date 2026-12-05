using System.Net;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using TMConcept.Core.Chat;
using TMConcept.Core.Models;
using TMConcept.Core.Providers;
using TMConcept.Core.Security;
using TMConcept.Providers.Catalog;
using TMConcept.Providers.Chat;
using TMConcept.Providers.Common;
using TMConcept.Providers.Google;
using TMConcept.Tests.Documents;

namespace TMConcept.Tests.Providers;

/// <summary>
/// Plan 0.1.98: Gemini chat with the user's own Google AI Studio key, against a fake server only (no request ever reaches Google): Gemini's
/// own request shape (key in a header, never in the address), the streamed answer with its thought parts and usage, the plain JSON answer,
/// the free tier's 429 with its own text, every way an answer ends badly, the second try without the optional fields, the free-tier models
/// of the catalog, the person photo guard in front of them and the masked AIza key and ya29 token.
/// </summary>
public sealed class GeminiChatTests
{
    private const string Key = "AIza" + "SyFAKEfake0123456789abcdefghijKLMNO"; // split: a fake key, kept out of the secret scan

    private const string Token = "ya29." + "a0FAKEfake0123456789abcdefghij"; // split: a fake token

    private static readonly EmbeddedModelCatalog Catalog = new();

    private static string Chunk(string json) => "data: " + json + "\r\n\r\n";

    private static string Stream(params string[] chunks) => string.Concat(chunks.Select(Chunk));

    private static (GoogleProvider Provider, FakeHttp Fake, RecordingLogger<ProviderHttp> Log) Create(FakeHttp fake)
    {
        var log = new RecordingLogger<ProviderHttp>();
        return (new GoogleProvider(new ProviderHttp(fake.Transport, log), NullLogger<GoogleProvider>.Instance), fake, log);
    }

    private static CatalogModel Flash => Catalog.Find(GoogleProvider.ProviderCode, "gemini-3.8-flash").ShouldNotBeNull();

    [Fact]
    public async Task AChatStreamsFromGeminisOwnAddressWithTheKeyInAHeaderAndReadsTextThoughtsAndUsage()
    {
        var (provider, fake, _) = Create(new FakeHttp().Answer(HttpStatusCode.OK, Stream(
            """{"candidates":[{"content":{"role":"model","parts":[{"text":"plan the scenes","thought":true}]}}],"usageMetadata":{"promptTokenCount":1200,"cachedContentTokenCount":200,"thoughtsTokenCount":40}}""",
            """{"candidates":[{"content":{"role":"model","parts":[{"text":"{\"ok\":"}]}}]}""",
            """{"candidates":[{"content":{"role":"model","parts":[{"text":"true}"}]},"finishReason":"STOP"}],"usageMetadata":{"promptTokenCount":1200,"cachedContentTokenCount":200,"candidatesTokenCount":5,"thoughtsTokenCount":40}}"""),
            "text/event-stream"));
        var chats = new ChatClientFactory([provider]);
        var client = chats.Create(Flash, Key);
        client.ShouldBeOfType<GeminiChatClient>();
        var schema = new JsonObject { ["type"] = "object" };
        var images = new[]
        {
            new ImagePart([1, 2, 3], "image/png", ImageRole.Content),
            new ImagePart([4], "image/gif", ImageRole.Content),
        };

        var answer = await client.SendAsync(new ChatRequest("system text", "user text", Schema: schema, MaxOutputTokens: 200_000, Effort: "high",
            Images: images), CancellationToken.None);

        answer.Text.ShouldBe("{\"ok\":true}", "the thought part is not the answer");
        answer.Usage.ShouldBe(new ChatUsage(1000, 200, 0, 45), "input without the cached part; thinking is billed as output");
        answer.StopReason.ShouldBe("STOP");
        var request = fake.Requests.Single();
        request.Method.ShouldBe(HttpMethod.Post);
        request.Uri.ShouldBe(new Uri("https://generativelanguage.googleapis.com/v1beta/models/gemini-3.8-flash:streamGenerateContent?alt=sse"));
        request.Uri.AbsoluteUri.ShouldNotContain(Key, Case.Sensitive, "the key goes in a header, never in the address");
        request.Headers["x-goog-api-key"].ShouldBe(Key);
        request.Headers.ContainsKey("Authorization").ShouldBeFalse();
        var body = JsonNode.Parse(request.Body)!;
        body["systemInstruction"]!["parts"]![0]!["text"]!.ToString().ShouldBe("system text");
        var parts = body["contents"]![0]!["parts"]!.AsArray();
        body["contents"]![0]!["role"]!.ToString().ShouldBe("user");
        parts.Count.ShouldBe(2, "the GIF is not a type Gemini reads inline");
        parts[0]!["inlineData"]!["mimeType"]!.ToString().ShouldBe("image/png");
        parts[0]!["inlineData"]!["data"]!.ToString().ShouldBe(Convert.ToBase64String([1, 2, 3]));
        parts[1]!["text"]!.ToString().ShouldBe("user text");
        var config = body["generationConfig"]!;
        config["maxOutputTokens"]!.GetValue<int>().ShouldBe(Flash.MaxOutputTokens, "lowered to the model's limit");
        config["responseMimeType"]!.ToString().ShouldBe("application/json");
        config["responseJsonSchema"]!.ToJsonString().ShouldBe(schema.ToJsonString());
        config["thinkingConfig"]!["thinkingLevel"]!.ToString().ShouldBe("high");
        body.ToJsonString().ShouldNotContain("temperature", Case.Sensitive, "no sampling parameters");

        var plain = ((GeminiChatClient)client).Body(new ChatRequest("s", "u", Effort: "extreme"));
        plain["generationConfig"]!["thinkingConfig"].ShouldBeNull("an effort the model does not list is not sent");
        plain["generationConfig"]!["responseMimeType"].ShouldBeNull("no schema, no JSON mode");
    }

    [Fact]
    public void APlainJsonAnswerAnObjectOrTheArrayOfAStreamWithoutSseIsReadToo()
    {
        var single = GeminiStreamReader.Parse("""
            {"candidates":[{"content":{"parts":[{"text":"hello"}]},"finishReason":"STOP"}],"usageMetadata":{"promptTokenCount":10,"candidatesTokenCount":2}}
            """);
        var array = GeminiStreamReader.Parse("""
            [{"candidates":[{"content":{"parts":[{"text":"hel"}]}}]},
             {"candidates":[{"content":{"parts":[{"text":"lo"}]},"finishReason":"STOP"}],"usageMetadata":{"promptTokenCount":10,"candidatesTokenCount":2}}]
            """);

        foreach (var answer in new[] { single, array })
        {
            answer.Text.ShouldBe("hello");
            answer.FinishReason.ShouldBe("STOP");
            answer.Usage.ShouldBe(new ChatUsage(10, 0, 0, 2));
            answer.Streamed.ShouldBeFalse();
        }
    }

    [Fact]
    public async Task TheFreeTiersLimitSaysItsOwnCodeAfterTheOneRetryAndNeitherTheKeyNorATokenReachesTheErrorOrTheLog()
    {
        var limit = """{"error":{"code":429,"message":"Quota exceeded for key """ + Key + """ (token """ + Token + """)","status":"RESOURCE_EXHAUSTED"}}""";
        var (provider, fake, log) = Create(new FakeHttp()
            .Answer(HttpStatusCode.TooManyRequests, limit, edit: r => r.Headers.RetryAfter = new(TimeSpan.FromSeconds(3)))
            .Answer(HttpStatusCode.TooManyRequests, limit));

        var error = await Should.ThrowAsync<ProviderException>(() => provider.CreateChat(Flash, Key).SendAsync(new ChatRequest("s", "u"), CancellationToken.None));

        error.Code.ShouldBe("rate.google");
        error.Status.ShouldBe(429);
        fake.Requests.Count.ShouldBe(2);
        fake.Delays.ShouldBe([TimeSpan.FromSeconds(3)]);
        error.Message.ShouldContain("Quota exceeded");
        error.Message.ShouldNotContain(Key);
        error.Message.ShouldNotContain(Token);
        log.All.ShouldContain("HTTP 429 (rate.google)");
        log.All.ShouldNotContain(Key);
        log.All.ShouldNotContain("SyFAKEfake0123456789");
        log.All.ShouldNotContain(Token);
        log.All.ShouldNotContain("a0FAKEfake0123456789");
    }

    [Fact]
    public async Task ACutABlockAnErrorChunkAndAStreamWithoutAnEndAreErrorsWithTheBilledUsage()
    {
        const string usage = """ "usageMetadata":{"promptTokenCount":100,"candidatesTokenCount":50} """;
        var (provider, _, log) = Create(new FakeHttp()
            .Answer(HttpStatusCode.OK, Stream("""{"candidates":[{"content":{"parts":[{"text":"half an ans"}]},"finishReason":"MAX_TOKENS"}],""" + usage + "}"), "text/event-stream")
            .Answer(HttpStatusCode.OK, Stream("""{"candidates":[{"content":{"parts":[{"text":"no"}]},"finishReason":"SAFETY"}],""" + usage + "}"), "text/event-stream")
            .Answer(HttpStatusCode.OK, Stream("""{"promptFeedback":{"blockReason":"PROHIBITED_CONTENT"},"usageMetadata":{"promptTokenCount":100}}"""), "text/event-stream")
            .Answer(HttpStatusCode.OK, Stream("""{"candidates":[{"content":{"parts":[{"text":"so far"}]}}],""" + usage + "}"), "text/event-stream")
            .Answer(HttpStatusCode.OK, Stream("""{"candidates":[{"content":{"parts":[{"text":"so far"}]}}],""" + usage + "}",
                """{"error":{"code":503,"message":"The model is overloaded","status":"UNAVAILABLE"}}"""), "text/event-stream"));
        var client = provider.CreateChat(Flash, Key);

        async Task<ProviderException> Fails() =>
            await Should.ThrowAsync<ProviderException>(() => client.SendAsync(new ChatRequest("s", "u", Stream: true), CancellationToken.None));

        var cut = await Fails();
        cut.Code.ShouldBe("truncated");
        cut.PartialText.ShouldBe("half an ans");
        cut.ChargedUsage.ShouldBe(new ChatUsage(100, 0, 0, 50));
        cut.StopReason.ShouldBe("MAX_TOKENS");

        var refused = await Fails();
        refused.Code.ShouldBe("refusal");
        refused.PartialText.ShouldBeEmpty("a blocked answer's text is not an answer");
        refused.StopReason.ShouldBe("SAFETY");

        var blocked = await Fails();
        blocked.Code.ShouldBe("refusal");
        blocked.StopReason.ShouldBe("PROHIBITED_CONTENT");
        blocked.ChargedUsage.ShouldBe(new ChatUsage(100, 0, 0, 0));

        var open = await Fails();
        open.Code.ShouldBe("incomplete");
        open.PartialText.ShouldBe("so far");

        var failed = await Fails();
        failed.Code.ShouldBe("busy");
        failed.Status.ShouldBe(503);
        failed.Message.ShouldContain("overloaded");
        failed.ChargedUsage.ShouldBe(new ChatUsage(100, 0, 0, 50));
        log.All.ShouldNotContain(Key);
    }

    [Fact]
    public async Task WhenGeminiRejectsTheOptionalFieldsTheRequestGoesOnceMoreWithoutThem()
    {
        var (provider, fake, _) = Create(new FakeHttp()
            .Answer(HttpStatusCode.BadRequest, """{"error":{"code":400,"message":"Unknown name \"responseJsonSchema\"","status":"INVALID_ARGUMENT"}}""")
            .Answer(HttpStatusCode.OK, Stream("""{"candidates":[{"content":{"parts":[{"text":"{}"}]},"finishReason":"STOP"}]}"""), "text/event-stream"));

        var answer = await provider.CreateChat(Flash, Key).SendAsync(new ChatRequest("s", "u", Schema: new JsonObject { ["type"] = "object" }, Effort: "low"),
            CancellationToken.None);

        answer.Text.ShouldBe("{}");
        fake.Requests.Count.ShouldBe(2);
        var first = JsonNode.Parse(fake.Requests[0].Body)!["generationConfig"]!;
        var second = JsonNode.Parse(fake.Requests[1].Body)!["generationConfig"]!;
        first["responseJsonSchema"].ShouldNotBeNull();
        first["thinkingConfig"].ShouldNotBeNull();
        second["responseJsonSchema"].ShouldBeNull();
        second["thinkingConfig"].ShouldBeNull();
        second["responseMimeType"]!.ToString().ShouldBe("application/json", "the JSON mode itself stays");
    }

    [Fact]
    public async Task AWrongKeyIsAuthAndARegionRefusalIsItsOwnCodeAndNeitherIsSentAgainWithoutTheOptionalFields()
    {
        // Plan 0.1.98: the Gemini API answers a wrong or revoked key with 400 API_KEY_INVALID (not 401) and the free tier from the EEA with
        // 400 FAILED_PRECONDITION; a 400 that names no optional field is not retried.
        const string wrongKey = """{"error":{"code":400,"message":"API key not valid. Please pass a valid API key.","status":"INVALID_ARGUMENT","details":[{"@type":"type.googleapis.com/google.rpc.ErrorInfo","reason":"API_KEY_INVALID","domain":"googleapis.com"}]}}""";
        const string region = """{"error":{"code":400,"message":"User location is not supported for the API use.","status":"FAILED_PRECONDITION"}}""";
        const string other = """{"error":{"code":400,"message":"Request contains an invalid argument.","status":"INVALID_ARGUMENT"}}""";
        var (provider, fake, log) = Create(new FakeHttp()
            .Answer(HttpStatusCode.BadRequest, wrongKey)
            .Answer(HttpStatusCode.BadRequest, region)
            .Answer(HttpStatusCode.BadRequest, other));
        var client = provider.CreateChat(Flash, Key);

        async Task<ProviderException> Fails() => await Should.ThrowAsync<ProviderException>(() =>
            client.SendAsync(new ChatRequest("s", "u", Schema: new JsonObject { ["type"] = "object" }, Effort: "low"), CancellationToken.None));

        var auth = await Fails();
        auth.Code.ShouldBe("auth");
        auth.Status.ShouldBe(400);
        auth.Message.ShouldContain("API key not valid");
        fake.Requests.Count.ShouldBe(1, "a wrong key is not sent again");

        var location = await Fails();
        location.Code.ShouldBe(GeminiErrorReader.LocationCode);
        fake.Requests.Count.ShouldBe(2, "a region refusal is not sent again");

        var bad = await Fails();
        bad.Code.ShouldBe("bad_request");
        fake.Requests.Count.ShouldBe(3, "a 400 that names no optional field is not sent again");
        log.All.ShouldContain("HTTP 400 (auth)");
        log.All.ShouldContain("API_KEY_INVALID");
        log.All.ShouldContain("HTTP 400 (location.google)");
        log.All.ShouldNotContain(Key);
    }

    [Fact]
    public async Task APlainBodyCutShortIsCountedAndEndsAsAnIncompleteAnswerNotAJsonError()
    {
        // Plan 0.1.98: a 200 body that starts like JSON and breaks off is a provider failure with its own code, not a JsonException.
        var cut = GeminiStreamReader.Parse("""{"candidates":[{"content":{"parts":[{"text":"hal""");
        cut.SkippedEvents.ShouldBe(1);
        cut.FinishReason.ShouldBeEmpty();
        var reader = new GeminiStreamReader();
        reader.Add("""{"candidates":[""");
        reader.Answer().SkippedEvents.ShouldBe(1);
        reader.Answer().SkippedEvents.ShouldBe(1, "asked again, the reader answers the same and does not throw");

        var (provider, _, _) = Create(new FakeHttp().Answer(HttpStatusCode.OK, """{"candidates":[{"content":{"parts":[{"text":"hal"""));

        var error = await Should.ThrowAsync<ProviderException>(() => provider.CreateChat(Flash, Key).SendAsync(new ChatRequest("s", "u"), CancellationToken.None));

        error.Code.ShouldBe("incomplete");
    }

    [Fact]
    public async Task TheCatalogsFreeTierGeminiModelsChatAndThePersonPhotoGuardAsksBeforeAFaceGoesToThem()
    {
        var gemini = Catalog.All.Where(m => m.Provider == GoogleProvider.ProviderCode && m.Capabilities.HasFlag(ModelCapability.Chat)).ToList();
        gemini.Select(m => m.Id).ShouldBe(["gemini-3.8-flash", "gemini-3.5-flash-lite"]);
        gemini.ShouldAllBe(m => m.FreeTier && m.Terms == GeminiFreeTierModelTerms.TermsCode && m.InputUsd > 0 && m.ContextTokens > 0 && m.MaxOutputTokens > 0
            && m.Capabilities.HasFlag(ModelCapability.Schema));
        Catalog.All.Where(m => m.Provider == GoogleProvider.ProviderCode && !m.Capabilities.HasFlag(ModelCapability.Chat))
            .ShouldAllBe(m => !m.FreeTier, "the voices and music are not marked by the chat models' free tier");

        var fake = new FakeChat().Answer(_ => new ChatResponse("ok", ChatUsage.Zero, null, "STOP", string.Empty));
        var guard = new PersonImageGuard(fake, new ModelTermsCatalog([new NvidiaTrialModelTerms(), new GeminiFreeTierModelTerms()]), NullLogger<PersonImageGuard>.Instance);
        var face = new ImagePart([1, 2, 3], "image/jpeg", ImageRole.Person);
        guard.RuleFor(Flash).ShouldBe(PersonImageRule.AskEachTime);

        var refused = await Should.ThrowAsync<PersonImageBlockedException>(() =>
            guard.Create(Flash, Key).SendAsync(new ChatRequest("s", "u", Images: [face]), CancellationToken.None));

        refused.Provider.ShouldBe(GoogleProvider.ProviderCode);
        refused.CanSendAnyway.ShouldBeTrue("the user may send it for one call");
        fake.Requests.ShouldBeEmpty("nothing is sent or paid when the guard refuses");
        (await guard.Create(Flash, Key).SendAsync(new ChatRequest("s", "u", Images: [new ImagePart([1], "image/png", ImageRole.Page)]), CancellationToken.None))
            .Text.ShouldBe("ok", "a page image is no person photo");
    }
}
