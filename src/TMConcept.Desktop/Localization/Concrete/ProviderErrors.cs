namespace TMConcept.Desktop.Localization;

/// <summary>
/// Turns a provider failure code into text (<c>provider.fail.&lt;code&gt;</c>). Plan 0.1.96: any code with a text of its own is shown (a
/// provider's own code such as <c>rate.nvidia</c> needs only its text, no list here); an unknown code reads as the generic one.
/// </summary>
public static class ProviderErrors
{
    /// <summary>The text of a code (a generic text for unknown codes).</summary>
    public static string Text(IAppText text, string code)
    {
        ArgumentNullException.ThrowIfNull(text);
        var key = "provider.fail." + code;
        return text[text.Has(key) ? key : "provider.fail.http"];
    }
}
