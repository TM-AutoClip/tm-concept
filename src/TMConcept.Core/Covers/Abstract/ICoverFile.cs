namespace TMConcept.Core.Covers;

/// <summary>The read side of <see cref="CoverFile"/> (code layout: every record is bound to a contract of its own).</summary>
public interface ICoverFile
{
    /// <summary>See <see cref="CoverFile.Hook"/>.</summary>
    string Hook { get; }

    /// <summary>See <see cref="CoverFile.ImagePrompt"/>.</summary>
    string ImagePrompt { get; }

    /// <summary>See <see cref="CoverFile.Layout"/>.</summary>
    string Layout { get; }

    /// <summary>See <see cref="CoverFile.RiskZone"/>.</summary>
    string RiskZone { get; }

    /// <summary>See <see cref="CoverFile.TextModel"/>.</summary>
    string TextModel { get; }

    /// <summary>See <see cref="CoverFile.ImageModel"/>.</summary>
    string ImageModel { get; }

    /// <summary>See <see cref="CoverFile.Width"/>.</summary>
    int Width { get; }

    /// <summary>See <see cref="CoverFile.Height"/>.</summary>
    int Height { get; }
}
