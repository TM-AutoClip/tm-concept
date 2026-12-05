using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using TMConcept.Core.Chat;
using TMConcept.Core.Models;
using TMConcept.Core.Providers;
using TMConcept.Providers.Anthropic;
using TMConcept.Providers.Catalog;
using TMConcept.Providers.Common;
using TMConcept.Providers.OpenAICompatible;
using TMConcept.Tests.Documents;

namespace TMConcept.Tests.Providers;

/// <summary>
/// 0.1.77 (plan "gece-plani-1-aralik-concept"): a failed request's log line carries the whole story (model, path, status, kind, request id,
/// time, headers, the answer and the request body) masked and cut; a picture never reaches it, not even as base64. Only fake networks.
/// </summary>
public sealed class ProviderErrorLogTests
{
    private const string Key = "fake-test-key-0123456789abcdefghij";

    private static readonly EmbeddedModelCatalog Catalog = new();

    [Fact]
    public async Task AFailedChatWritesItsRequestBodyMaskedAndCutOnlyOnTheError()
    {
        var fake = new FakeHttp()
            .Answer(HttpStatusCode.Unauthorized, """{"error":{"message":"invalid key nvapi-AbCdEfGhIjKlMnOpQrStUv","code":"invalid_api_key"}}""",
                edit: r => r.Headers.Add("x-request-id", "req-42"));
        var log = new RecordingLogger<ProviderHttp>();
        var provider = new OpenAIProvider(new ProviderHttp(fake.Transport, log), NullLogger<OpenAIProvider>.Instance);
        var model = Catalog.All.First(m => m.Provider == "openai" && m.Capabilities.HasFlag(ModelCapability.Chat));
        var prompt = "Write about bridges. " + string.Join(" ", Enumerable.Repeat("bridge", 1200)) + " api_key=sk-or-" + "v1-abcdefghijklmnopqrstuvwx";

        var error = await Should.ThrowAsync<ProviderException>(() => provider.CreateChat(model, Key).SendAsync(new ChatRequest("system", prompt),
            CancellationToken.None));

        error.Code.ShouldBe("auth");
        var line = log.Lines.Single(l => l.Contains("HTTP 401", StringComparison.Ordinal));
        line.ShouldContain(model.Id);
        line.ShouldContain("(auth)");
        line.ShouldContain("request req-42");
        line.ShouldContain("/chat/completions");
        line.ShouldContain(" ms,");
        line.ShouldContain("sent: ");
        line.ShouldContain("Write about bridges.");
        line.ShouldContain("bytes in all)", customMessage: "the request body is cut to 4 KB");
        line.ShouldNotContain(Key);
        line.ShouldNotContain("nvapi-AbCdEfGhIjKlMnOpQrStUv");
        line.ShouldNotContain("v1-abcdefghijklmnopqrstuvwx"); // split above: a fake key, kept out of the secret scan
        Encoding.UTF8.GetByteCount(line).ShouldBeLessThan(ProviderErrorLog.RequestBodyMaxBytes + ProviderErrorLog.AnswerMaxBytes + 2000);
    }

    [Fact]
    public async Task ASuccessfulChatNeverWritesItsRequestBody()
    {
        var fake = new FakeHttp().Answer(HttpStatusCode.OK,
            """{"choices":[{"message":{"content":"hello"},"finish_reason":"stop"}],"usage":{"prompt_tokens":3,"completion_tokens":1}}""");
        var log = new RecordingLogger<ProviderHttp>();
        var provider = new OpenAIProvider(new ProviderHttp(fake.Transport, log), NullLogger<OpenAIProvider>.Instance);
        var model = Catalog.All.First(m => m.Provider == "openai" && m.Capabilities.HasFlag(ModelCapability.Chat));

        await provider.CreateChat(model, Key).SendAsync(new ChatRequest("system", "a secret plan of the user"), CancellationToken.None);

        log.All.ShouldNotContain("a secret plan of the user");
        log.All.ShouldNotContain("sent: ");
    }

    [Fact]
    public async Task AFailedRequestWithImagesWritesOnlyHowManyAndHowLarge()
    {
        var fake = new FakeHttp().Answer(HttpStatusCode.BadRequest, """{"error":{"message":"image too large"}}""");
        var log = new RecordingLogger<ProviderHttp>();
        var provider = new AnthropicProvider(new ProviderHttp(fake.Transport, log), NullLogger<AnthropicProvider>.Instance);
        var model = Catalog.All.First(m => m.Provider == "anthropic" && m.Capabilities.HasFlag(ModelCapability.Chat));
        // Zero bytes: their base64 ("AAAA…") has no "+" or "/" that the JSON writer would escape.
        var picture = new byte[3 * 1024];
        var base64 = Convert.ToBase64String(picture);

        await Should.ThrowAsync<ProviderException>(() => provider.CreateChat(model, Key).SendAsync(
            new ChatRequest("system", "describe it", Images: [new ImagePart(picture, "image/png", ImageRole.Content), new ImagePart(picture, "image/png", ImageRole.Content)]),
            CancellationToken.None));

        fake.Requests.ShouldHaveSingleItem().Body.ShouldContain(base64[..64], customMessage: "the request itself carried the picture");
        log.All.ShouldContain("sent: 2 images, 6 KB (not written)");
        log.All.ShouldNotContain(base64[..64]);
        log.All.ShouldNotContain("describe it");
    }

    [Fact]
    public async Task Base64InATextBodyIsWrittenAsItsSizeEvenWithoutImageParts()
    {
        var picture = new byte[4096];
        Random.Shared.NextBytes(picture);
        var base64 = Convert.ToBase64String(picture);
        var fake = new FakeHttp().Answer(HttpStatusCode.BadGateway, "{}");
        var log = new RecordingLogger<ProviderHttp>();
        var call = new ProviderCall("Own", "own-model", ProviderHeaders.RequestIdDefaults, new StandardErrorReader());

        await Should.ThrowAsync<ProviderException>(() => new ProviderHttp(fake.Transport, log).SendAsync(() => new HttpRequestMessage(HttpMethod.Post,
            "https://own.example/v1/x")
        {
            Content = new StringContent("{\"image\":\"data:image/png;base64," + base64 + "\",\"raw\":\"" + base64 + "\"}", Encoding.UTF8, "application/json"),
        }, call, Key, CancellationToken.None));

        log.All.ShouldContain("<base64, ");
        log.All.ShouldNotContain(base64[..64]);
    }

    [Fact]
    public async Task AFormBodyWithAnOAuthCodeAndSecretsIsMasked()
    {
        var fake = new FakeHttp().Answer(HttpStatusCode.BadRequest, """{"error":"invalid_grant","refresh_token":"1//0abcdefghijklmnopqrstuvwxyz"}""");
        var log = new RecordingLogger<ProviderHttp>();
        var call = new ProviderCall("Google", string.Empty, ProviderHeaders.RequestIdDefaults, new StandardErrorReader());

        await Should.ThrowAsync<ProviderException>(() => new ProviderHttp(fake.Transport, log).SendAsync(() => new HttpRequestMessage(HttpMethod.Post,
            "https://oauth.example/token")
        {
            Content = new FormUrlEncodedContent([
                new("code", "4/0AbCdEfGhIjKlMnOp"), new("code_verifier", "verifier-value-123456"), new("client_secret", "GOCSPX-secret-value"),
                new("grant_type", "authorization_code"),
            ]),
        }, call, Key, CancellationToken.None));

        log.All.ShouldContain("grant_type=authorization_code", customMessage: "the rest of the body is written");
        log.All.ShouldNotContain("4/0AbCdEfGhIjKlMnOp");
        log.All.ShouldNotContain("4%2F0AbCdEfGhIjKlMnOp");
        log.All.ShouldNotContain("verifier-value-123456");
        log.All.ShouldNotContain("GOCSPX-secret-value");
        log.All.ShouldNotContain("1//0abcdefghijklmnopqrstuvwxyz");
    }

    [Fact]
    public async Task AJsonOAuthCodeInARequestBodyIsMasked()
    {
        var fake = new FakeHttp().Answer(HttpStatusCode.Forbidden, """{"error":{"message":"bad code"}}""");
        var log = new RecordingLogger<ProviderHttp>();
        var call = new ProviderCall("OpenRouter", string.Empty, ProviderHeaders.RequestIdDefaults, new StandardErrorReader());

        await Should.ThrowAsync<ProviderException>(() => new ProviderHttp(fake.Transport, log).SendAsync(() => new HttpRequestMessage(HttpMethod.Post,
            "https://openrouter.example/api/v1/auth/keys")
        {
            Content = new StringContent("""{"code":"the-oauth-code-123","code_verifier":"pkce-verifier-456"}""", Encoding.UTF8, "application/json"),
        }, call, Key, CancellationToken.None));

        log.All.ShouldNotContain("the-oauth-code-123");
        log.All.ShouldNotContain("pkce-verifier-456");
    }
}
