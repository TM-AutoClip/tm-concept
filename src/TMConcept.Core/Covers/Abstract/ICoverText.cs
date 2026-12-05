using TMConcept.Core.Images;

namespace TMConcept.Core.Covers;

/// <summary>The read side of <see cref="CoverText"/> (code layout: every record is bound to a contract of its own).</summary>
public interface ICoverText
{
    /// <summary>See <see cref="CoverText.Hook"/>.</summary>
    string Hook { get; }

    /// <summary>See <see cref="CoverText.ImagePrompt"/>.</summary>
    string ImagePrompt { get; }

    /// <summary>See <see cref="CoverText.Layout"/>.</summary>
    TextZone Layout { get; }

    /// <summary>See <see cref="CoverText.RiskZone"/>.</summary>
    TextZone RiskZone { get; }
}
