using TMConcept.Core.Security;

namespace TMConcept.Core.Models;

/// <summary>
/// NVIDIA's API trial (build.nvidia.com, plan 0.1.95/0.1.96): for trial and personal evaluation only, inputs may be used to improve the
/// models, and no photo of a person may be sent, so a person photo never goes to a model under these terms, not even when the user asks.
/// </summary>
public sealed class NvidiaTrialModelTerms : ModelTermsBase
{
    /// <summary>The catalog's code of these terms.</summary>
    public const string TermsCode = "nvidia-trial";

    /// <inheritdoc />
    public override string Code => TermsCode;

    /// <inheritdoc />
    public override PersonImageRule PersonImages => PersonImageRule.Never;
}
