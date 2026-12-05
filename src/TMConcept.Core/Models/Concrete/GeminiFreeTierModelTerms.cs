using TMConcept.Core.Security;

namespace TMConcept.Core.Models;

/// <summary>
/// The Gemini API's free tier (plan 0.1.98): a key without billing calls these models free with small limits, and Google may read what is
/// sent and use it to improve its products, so a person photo is not sent unless the user says so for that one call. The same models are
/// paid with a billed key (<see cref="AlsoPaid"/>: the catalog's price is what such a key pays). In the EEA, the UK and Switzerland only the
/// paid tier may be used (the key page and the guide say so to everyone).
/// </summary>
public sealed class GeminiFreeTierModelTerms : ModelTermsBase
{
    /// <summary>The catalog's code of these terms.</summary>
    public const string TermsCode = "gemini-free-tier";

    /// <inheritdoc />
    public override string Code => TermsCode;

    /// <inheritdoc />
    public override PersonImageRule PersonImages => PersonImageRule.AskEachTime;

    /// <inheritdoc />
    public override bool AlsoPaid => true;
}
