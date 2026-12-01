using Shouldly;
using TMConcept.Core.Security;

namespace TMConcept.Tests.Core;

public sealed class RedactorTests
{
    [Theory]
    [InlineData("x-api-key: abcdefghijklmnop")]
    [InlineData("Authorization: Bearer abcdefghijklmnop")]
    [InlineData("{\"api_key\":\"abcdefghijklmnop\"}")]
    [InlineData("https://x.example/?key=abcdefghijklmnop")]
    public void SecretsAreMasked(string text) => Redactor.Redact(text).ShouldNotContain("abcdefghijklmnop");

    // 1 Dec 2026 (plan G6): the NVIDIA key and the OAuth secrets, before the NVIDIA provider and the OpenRouter sign-in come.
    [Theory]
    [InlineData("401 for key nvapi-abcdefghijklmnopABCDEFGH1234")]
    [InlineData("grant_type=refresh_token&refresh_token=abcdefghijklmnop&client_id=x")]
    [InlineData("{\"refresh_token\": \"abcdefghijklmnop\", \"token_type\": \"Bearer\"}")]
    [InlineData("{\"id_token\":\"abcdefghijklmnop\"}")]
    [InlineData("client_secret=abcdefghijklmnop")]
    [InlineData("{\"client_secret\":\"abcdefghijklmnop\"}")]
    [InlineData("code_verifier=abcdefghijklmnop&code_challenge_method=S256")]
    [InlineData("{\"code\":\"x\",\"code_verifier\":\"abcdefghijklmnop\"}")]
    [InlineData("GET http://localhost:3000/callback?code=abcdefghijklmnop&state=s")]
    [InlineData("redirect: http://127.0.0.1:5000/?state=s&code=abcdefghijklmnop")]
    [InlineData("Authorization: ya29." + "abcdefghijklmnop-QRST_uvw")] // split: a fake token, kept out of the secret scan
    [InlineData("token ya29.a0abcdefghijklmnop.QRST")]
    [InlineData("\"refresh\": 1//0abcdefghijklmnopQRSTUV")]
    // 0.1.77: a form body that starts with the OAuth code, an OpenRouter key and a Google API key (split: fake keys, kept out of the secret scan).
    [InlineData("code=abcdefghijklmnop&code_verifier=x&grant_type=authorization_code")]
    [InlineData("used sk-or-" + "v1-abcdefghijklmnop0123456789")]
    [InlineData("key AIza" + "Syabcdefghijklmnop0123456789abcdefg")]
    [InlineData("{\"client_secret\": \"abcdefghijklmnop\", \"id_token\": \"abcdefghijklmnop\"}")]
    public void OAuthAndNvidiaSecretsAreMasked(string text)
    {
        var masked = Redactor.Redact(text);
        masked.ShouldNotContain("abcdefghijklmnop");
        masked.ShouldContain("***");
    }

    [Theory]
    [InlineData("HTTP 429 code=429 after 3 s")]
    [InlineData("{\"error\":{\"code\":\"invalid_api_key\",\"message\":\"m\"}}")]
    [InlineData("max_tokens=4000 prompt_tokens=12")]
    [InlineData("{\"token_type\":\"Bearer\",\"max_tokens\":\"4000\"}")]
    [InlineData("code_challenge_method=S256")]
    public void WhatTheLogNeedsStays(string text) => Redactor.Redact(text).ShouldBe(text);

    [Fact]
    public void KeyLikeTextIsMasked() => Redactor.Redact("used sk-ant-" + new string('Z', 24)).ShouldNotContain(new string('Z', 24));

    [Fact]
    public void KnownValuesAreMasked() => Redactor.Redact("echo: my-secret-value-1", ["my-secret-value-1"]).ShouldBe("echo: ***");

    [Fact]
    public void AShortUserChosenTokenIsMaskedAsAWholeWord()
    {
        // llama-server --api-key secret: the patterns cannot know the word, the value can (0.1.16 skipped values under 8 characters).
        Redactor.Redact("401: invalid api key 'secret' (secret)", ["secret"]).ShouldBe("401: invalid api key '***' (***)");
        Redactor.Redact("the secretary said no", ["secret"]).ShouldBe("the secretary said no", "a short value never cuts letters out of a word");
        Redactor.Redact("key=a1", ["a1"]).ShouldNotContain("a1");
    }

    [Fact]
    public void MaskShowsOnlyTheEnds() => Redactor.Mask("abcd1234567890wxyz").ShouldBe("abcd…wxyz");

    // 0.1.77: an error line's text (a request body, a narration) is masked, then cut to its bytes, never inside a character.
    [Fact]
    public void AnExcerptIsMaskedAndCutToItsBytes()
    {
        var text = "nvapi-abcdefghijklmnopABCDEFGH1234 " + new string('ş', 2000);
        var excerpt = Redactor.Excerpt(text, 1024, []);

        excerpt.ShouldNotContain("abcdefghijklmnop");
        excerpt.ShouldEndWith(" bytes in all)");
        var kept = excerpt[..excerpt.IndexOf('…', StringComparison.Ordinal)];
        System.Text.Encoding.UTF8.GetByteCount(kept).ShouldBeLessThanOrEqualTo(1024);
        kept.ShouldNotContain('�', customMessage: "never cut inside a two-byte letter");
        Redactor.Cut("short", 1024).ShouldBe("short");
    }
}
