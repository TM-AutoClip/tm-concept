namespace TMConcept.Core.Security;

/// <summary>What the person image guard does with a person photo for a model (plan 0.1.95; new values are added at the end).</summary>
public enum PersonImageRule
{
    /// <summary>Sent as any other image (a paid model with the usual terms).</summary>
    Send = 0,

    /// <summary>Not sent by default; the user may say "send anyway" for one call (a free-tier model whose terms allow it).</summary>
    AskEachTime = 1,

    /// <summary>Never sent, not even when the user asks (terms that forbid person photos, such as NVIDIA's trial).</summary>
    Never = 2,
}
