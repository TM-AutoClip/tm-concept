namespace TMConcept.Providers.Common;

/// <summary>
/// What a failed request's log line carries besides its status (0.1.77, plan "gece-plani-1-aralik-concept": "hata anında tam ayrıntı; metin
/// evet, medya hayır"): the request body and the answer, masked and cut, written only when the request failed. Never a picture, a sound or
/// any other binary: a request with images says how many and how large, a body that is not text says only its type and size.
/// </summary>
public static class ProviderErrorLog
{
    /// <summary>The most of a failed request's body written (UTF-8 bytes).</summary>
    public const int RequestBodyMaxBytes = 4 * 1024;

    /// <summary>The most of a failed answer's body written (UTF-8 bytes).</summary>
    public const int AnswerMaxBytes = 4 * 1024;

    /// <summary>A run of base64 at least this long inside a text body is written as its size, never as itself.</summary>
    public const int Base64RunMin = 256;

    /// <summary>Media types whose body is text (also any type ending in <c>+json</c> or starting with <c>text/</c>).</summary>
    public static readonly IReadOnlyList<string> TextTypes = ["application/json", "application/x-www-form-urlencoded", "application/xml"];

    /// <summary>
    /// What a log line writes in place of a body that carries a secret as a whole (<see cref="ProviderCall.SensitiveBody"/>, plan 0.1.97).
    /// </summary>
    public const string LeftOut = "(not written: it carries a sign-in secret)";
}
