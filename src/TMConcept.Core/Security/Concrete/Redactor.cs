using System.Text.RegularExpressions;

namespace TMConcept.Core.Security;

/// <summary>
/// Safety net for logs and error texts: masks anything that looks like an API key, a bearer header, a secret query value or a key field in
/// JSON. Code never logs secrets on purpose; this catches what a provider echoes back in an error body. Known keys can also be masked by
/// value (<see cref="Redact(string?, IEnumerable{string})"/>).
/// </summary>
public static partial class Redactor
{
    /// <summary>Secret values shorter than this are masked only where they stand as a whole word.</summary>
    public const int WholeWordBelow = 8;

    /// <summary>The text with secrets replaced by <c>***</c>.</summary>
    public static string Redact(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text ?? string.Empty;
        }

        var result = KeyLike().Replace(text, "***");
        result = QueryValue().Replace(result, m => m.Groups[1].Value + "=***");
        result = QueryCode().Replace(result, m => m.Groups[1].Value + "=***");
        result = Bearer().Replace(result, m => m.Groups[1].Value + " ***");
        result = HeaderValue().Replace(result, m => m.Groups[1].Value + "***");
        result = JsonValue().Replace(result, m => m.Groups[1].Value + "\"***\"");
        return result;
    }

    /// <summary>
    /// The text with the given secret values masked too, whatever their length: a local server's token is chosen by the user and may be a
    /// short word (<c>llama-server --api-key secret</c>), which the patterns cannot recognise. A value of
    /// <see cref="WholeWordBelow"/> characters or more is masked wherever it occurs; a shorter one only as a whole word, so a short
    /// token does not cut letters out of the words around it.
    /// </summary>
    public static string Redact(string? text, IEnumerable<string> secrets)
    {
        ArgumentNullException.ThrowIfNull(secrets);
        var result = text ?? string.Empty;
        foreach (var secret in secrets.Where(s => !string.IsNullOrEmpty(s)).OrderByDescending(s => s.Length))
        {
            result = secret.Length >= WholeWordBelow
                ? result.Replace(secret, "***", StringComparison.Ordinal)
                : Regex.Replace(result, @"(?<![\p{L}\p{N}_])" + Regex.Escape(secret) + @"(?![\p{L}\p{N}_])", "***", RegexOptions.CultureInvariant,
                    TimeSpan.FromSeconds(1));
        }

        return Redact(result);
    }

    /// <summary>
    /// The text masked (<see cref="Redact(string?, IEnumerable{string})"/>) and cut to <paramref name="maxBytes"/> UTF-8 bytes
    /// (<see cref="Cut"/>): a request body or a narration text on an error line (0.1.77).
    /// </summary>
    public static string Excerpt(string? text, int maxBytes, IEnumerable<string> secrets) => Cut(Redact(text, secrets), maxBytes);

    /// <summary>
    /// The text cut to at most <paramref name="maxBytes"/> UTF-8 bytes, never inside a character, with "… (cut, N bytes in all)" after a cut
    /// (the note is not counted).
    /// </summary>
    public static string Cut(string? text, int maxBytes)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxBytes);
        var value = text ?? string.Empty;
        var bytes = System.Text.Encoding.UTF8.GetBytes(value);
        if (bytes.Length <= maxBytes)
        {
            return value;
        }

        // The first byte left out may be the middle of a character: the cut moves back to that character's start.
        var cut = maxBytes;
        while (cut > 0 && (bytes[cut] & 0xC0) == 0x80)
        {
            cut--;
        }

        return System.Text.Encoding.UTF8.GetString(bytes, 0, cut) + "… (cut, " + bytes.Length.ToString(System.Globalization.CultureInfo.InvariantCulture)
            + " bytes in all)";
    }

    /// <summary>Masks a key for display: only the first four and the last four characters (<c>sk-a…wxyz</c>).</summary>
    public static string Mask(string? key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return string.Empty;
        }

        return key.Length <= 12 ? new string('•', key.Length) : key[..4] + "…" + key[^4..];
    }

    // Provider keys (OpenAI / Anthropic / OpenRouter / DeepSeek "sk-…", Google "AIza…", fal "uuid:hex", Z.ai "hex.secret", NVIDIA API
    // "nvapi-…"), Google OAuth access tokens ("ya29.…") and refresh tokens ("1//0…"), GitHub tokens, AWS access key ids, Slack tokens and JSON
    // web tokens (an OpenID id_token is one). nvapi- and the OAuth shapes came on 1 Dec 2026 (plan "gelistirici-todo-concept-plani" G6),
    // before the NVIDIA provider and the OpenRouter sign-in, so their first error body is already masked.
    [GeneratedRegex(@"(?<![A-Za-z0-9_-])(?:sk-(?:ant-|proj-|or-v1-)?[A-Za-z0-9_-]{16,}|nvapi-[A-Za-z0-9_-]{16,}|ya29\.[A-Za-z0-9._-]{16,}|1//0[A-Za-z0-9_-]{20,}|AIza[0-9A-Za-z_-]{30,}|[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}:[0-9a-f]{32}|[0-9a-f]{32}\.[A-Za-z0-9]{16}|(?:gh[pousr]_|github_pat_)[A-Za-z0-9_]{20,}|AKIA[0-9A-Z]{16}|xox[abprs]-[A-Za-z0-9-]{10,}|eyJ[A-Za-z0-9_-]{8,}\.eyJ[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]{8,})")]
    private static partial Regex KeyLike();

    // A secret's name in a query or a form body: the plain names and any word_ in front of them (refresh_token, id_token, client_secret,
    // code_verifier; until 1 Dec 2026 "\btoken" missed refresh_token because "_" is a word character).
    [GeneratedRegex(@"\b((?:[A-Za-z0-9]+_)*(?:api_?key|key|token|password|secret|verifier)\s*)=[^&\s""']+", RegexOptions.IgnoreCase)]
    private static partial Regex QueryValue();

    // The OAuth authorization code of a redirect (…/callback?code=…&state=…). Only as a query or form value (after ? or &, or at the very
    // start of the text: a form body "code=…&code_verifier=…", 0.1.77): a log line's own "code=429" is a status, not a secret, and a log line
    // never starts with it (it starts with its time).
    [GeneratedRegex(@"((?:^|[?&])code)=[^&\s""'#]+", RegexOptions.IgnoreCase)]
    private static partial Regex QueryCode();

    [GeneratedRegex(@"\b(Bearer|Key|Basic)\s+[A-Za-z0-9._~+/=:-]{8,}", RegexOptions.IgnoreCase)]
    private static partial Regex Bearer();

    [GeneratedRegex(@"((?:x-api-key|x-goog-api-key|authorization)\s*[:=]\s*)[^\s,;""']{8,}", RegexOptions.IgnoreCase)]
    private static partial Regex HeaderValue();

    // JSON fields by the same names as the query (refresh_token, id_token, client_secret, code_verifier...). A JSON "code" is not one: error
    // bodies use it for the error's kind ("code": "invalid_api_key"), which the log needs.
    [GeneratedRegex(@"(""(?:[A-Za-z0-9]+_)*(?:api_?key|key|token|password|secret|verifier)""\s*:\s*)""[^""]*""", RegexOptions.IgnoreCase)]
    private static partial Regex JsonValue();
}
